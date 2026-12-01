using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Uptime.Connections
{
    // This type uses only System APIs. Strings crossing this boundary are already serialized,
    // owned records; neither the worker nor the exporter can access Unity/simulation objects.
    public sealed class ConnectionsRunJournal
    {
        public const int DefaultCapacityBytes = 4 * 1024 * 1024;
        public const int DefaultCapacityRecords = 1024;
        public const double FlushSeconds = 2;
        private readonly object gate = new object();
        private readonly Queue<Item> queue = new Queue<Item>();
        private readonly Thread worker;
        private readonly int capacityBytes, capacityRecords;
        private readonly string path, exportPath;
        private readonly Func<string, Stream> open;
        private readonly double flushSeconds;
        private bool closing, finished;
        private string error;
        private long accepted, flushed, pendingBytes, writtenBytes, writeTicks, exportTicks;
        private int pendingRecords, peakRecords;
        private long peakBytes;
        private sealed class Item
        {
            public string Line;
            public int Bytes;
            public long Ticket;
            public bool Flush, Export;
        }

        public ConnectionsRunJournal(string path, string exportPath,
            int capacityBytes = DefaultCapacityBytes, int capacityRecords = DefaultCapacityRecords,
            Func<string, Stream> open = null, double flushSeconds = FlushSeconds)
        {
            this.path = path; this.exportPath = exportPath;
            this.capacityBytes = capacityBytes; this.capacityRecords = capacityRecords;
            this.flushSeconds = Math.Max(.01, flushSeconds);
            this.open = open ?? (p => new FileStream(p, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
            worker = new Thread(WriteLoop) { IsBackground = true, Name = "Uptime run journal" };
            worker.Start();
        }
        public string Error { get { lock (gate) return error; } }
        public bool Finished { get { lock (gate) return finished; } }
        public long PendingBytes { get { lock (gate) return pendingBytes; } }
        public int PendingRecords { get { lock (gate) return pendingRecords; } }
        public long PeakPendingBytes { get { lock (gate) return peakBytes; } }
        public int PeakPendingRecords { get { lock (gate) return peakRecords; } }
        public long FlushedTicket { get { lock (gate) return flushed; } }
        public long WrittenBytes => Interlocked.Read(ref writtenBytes);
        public long WriteTicks => Interlocked.Read(ref writeTicks);
        public long ExportTicks => Interlocked.Read(ref exportTicks);
        public static string Record(string kind, string json) =>
            "{\"journalVersion\":1,\"kind\":\"" + kind + "\",\"data\":" + json + "}";

        // Includes the in-flight record, UTF-16 storage, UTF-8 byte budget and queue overhead.
        // Capacity exhaustion fails recording immediately; gameplay never waits for queue space.
        public long Append(string line, bool flush = false, bool export = false)
        {
            int bytes = line == null ? 128 : checked(line.Length * 2 + Encoding.UTF8.GetByteCount(line) + 128);
            lock (gate)
            {
                if (closing || error != null) return 0;
                if (pendingRecords >= capacityRecords || bytes > capacityBytes - pendingBytes)
                {
                    error = "Recorder queue capacity exceeded; recording stopped. Earlier complete journal records remain recoverable.";
                    closing = true; Monitor.PulseAll(gate); return 0;
                }
                var item = new Item { Line = line, Bytes = bytes, Ticket = ++accepted, Flush = flush, Export = export };
                queue.Enqueue(item); pendingBytes += bytes; pendingRecords++;
                peakBytes = Math.Max(peakBytes, pendingBytes); peakRecords = Math.Max(peakRecords, pendingRecords);
                Monitor.PulseAll(gate); return item.Ticket;
            }
        }
        public void Fail(string message)
        {
            lock (gate) { if (error == null) error = message; closing = true; Monitor.PulseAll(gate); }
        }
        public void Complete() { lock (gate) { closing = true; Monitor.PulseAll(gate); } }
        public bool WaitForFlush(long ticket, int milliseconds)
        {
            var clock = Stopwatch.StartNew();
            lock (gate)
            {
                while (flushed < ticket && !finished && error == null)
                {
                    int remaining = milliseconds - (int)clock.ElapsedMilliseconds;
                    if (remaining <= 0) break;
                    Monitor.Wait(gate, remaining);
                }
                return ticket > 0 && flushed >= ticket && error == null;
            }
        }
        public bool Join(int milliseconds) => worker.Join(milliseconds);
        private void WriteLoop()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var stream = open(path))
                using (var output = new StreamWriter(stream, new UTF8Encoding(false), 64 * 1024))
                {
                    var clock = Stopwatch.StartNew(); double nextFlush = flushSeconds;
                    long writtenTicket = 0; bool dirty = false;
                    while (true)
                    {
                        Item item = null;
                        lock (gate)
                        {
                            if (queue.Count == 0 && !closing)
                                Monitor.Wait(gate, Math.Max(1, (int)((nextFlush - clock.Elapsed.TotalSeconds) * 1000)));
                            if (queue.Count > 0) item = queue.Dequeue();
                            else if (closing) break;
                        }
                        if (item != null)
                        {
                            long start = Stopwatch.GetTimestamp();
                            if (item.Line != null) { output.Write(item.Line); output.Write('\n'); dirty = true; }
                            writtenTicket = item.Ticket;
                            if (item.Flush || clock.Elapsed.TotalSeconds >= nextFlush)
                            {
                                Flush(output, writtenTicket); dirty = false; nextFlush = clock.Elapsed.TotalSeconds + flushSeconds;
                            }
                            Interlocked.Add(ref writeTicks, Stopwatch.GetTimestamp() - start);
                            if (item.Export)
                            {
                                start = Stopwatch.GetTimestamp();
                                ConnectionsJournalExport.Convert(path, exportPath);
                                Interlocked.Add(ref exportTicks, Stopwatch.GetTimestamp() - start);
                            }
                            lock (gate)
                            {
                                pendingRecords--; pendingBytes -= item.Bytes;
                                // Diagnostic export barriers complete only after the export is visible.
                                if (item.Flush) { flushed = item.Ticket; Monitor.PulseAll(gate); }
                            }
                        }
                        else if (clock.Elapsed.TotalSeconds >= nextFlush)
                        {
                            if (dirty) { Flush(output, writtenTicket); dirty = false; }
                            nextFlush = clock.Elapsed.TotalSeconds + flushSeconds;
                        }
                    }
                    Flush(output, writtenTicket);
                }
                long exportStart = Stopwatch.GetTimestamp();
                ConnectionsJournalExport.Convert(path, exportPath);
                Interlocked.Add(ref exportTicks, Stopwatch.GetTimestamp() - exportStart);
            }
            catch (Exception exception)
            {
                lock (gate) if (error == null) error = "Journal writer failed: " + exception.Message;
            }
            finally
            {
                lock (gate)
                {
                    queue.Clear(); pendingBytes = 0; pendingRecords = 0;
                    closing = true; finished = true; Monitor.PulseAll(gate);
                }
            }
        }
        private void Flush(StreamWriter output, long ticket)
        {
            string stamp = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            output.Write(Record("saved", "\"" + stamp + "\"")); output.Write('\n');
            output.Flush(); // OS-visible checkpoint; no claim of surviving power loss without fsync.
            Interlocked.Exchange(ref writtenBytes, output.BaseStream.Position);
            // Export barriers are acknowledged by the caller after conversion, not here.
        }
    }

    // Three sequential passes over one closed/checkpointed file. Memory is bounded by its
    // largest line plus final run metadata, independent of accumulated event/snapshot history.
    public static class ConnectionsJournalExport
    {
        private const string Prefix = "{\"journalVersion\":1,\"kind\":\"";
        public static void Convert(string journalPath, string jsonPath)
        {
            string metadata = null, saved = "\"\"", ended = "\"\"";
            foreach (var item in Records(journalPath))
            {
                switch (item.Key)
                {
                    case "run": metadata = item.Value; break;
                    case "saved": saved = item.Value; break;
                    case "end": ended = item.Value; break;
                    case "event": case "snapshot": break;
                    default: throw new InvalidDataException("Unknown journal record kind: " + item.Key);
                }
            }
            if (metadata == null) throw new InvalidDataException("Journal has no complete run metadata.");
            metadata = metadata.Replace("\"lastSavedUtc\":\"\"", "\"lastSavedUtc\":" + saved)
                .Replace("\"endedUtc\":\"\"", "\"endedUtc\":" + ended);
            string temp = jsonPath + ".tmp";
            using (var output = new StreamWriter(temp, false, new UTF8Encoding(false), 64 * 1024))
            {
                output.Write("{\n\"schemaVersion\":4,\n\"run\":"); output.Write(metadata);
                WriteArray(output, journalPath, "event", "events");
                WriteArray(output, journalPath, "snapshot", "snapshots");
                output.Write("\n}\n");
            }
            if (File.Exists(jsonPath))
            {
                try { File.Replace(temp, jsonPath, null); }
                catch (IOException) { File.Copy(temp, jsonPath, true); File.Delete(temp); }
            }
            else File.Move(temp, jsonPath);
        }
        private static void WriteArray(StreamWriter output, string path, string kind, string name)
        {
            output.Write(",\n\""); output.Write(name); output.Write("\":[\n"); bool first = true;
            foreach (var item in Records(path))
            {
                if (item.Key != kind) continue;
                if (!first) output.Write(",\n"); first = false; output.Write(item.Value);
            }
            output.Write("\n]");
        }
        private static IEnumerable<KeyValuePair<string, string>> Records(string path)
        {
            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                bool terminated = false;
                if (file.Length > 0) { file.Seek(-1, SeekOrigin.End); terminated = file.ReadByte() == '\n'; file.Position = 0; }
                using (var input = new StreamReader(file, Encoding.UTF8))
                {
                    string line;
                    while ((line = input.ReadLine()) != null)
                    {
                        if (input.EndOfStream && !terminated) yield break;
                        if (!line.StartsWith(Prefix, StringComparison.Ordinal) || !line.EndsWith("}", StringComparison.Ordinal))
                            throw new InvalidDataException("Invalid complete journal line.");
                        int split = line.IndexOf("\",\"data\":", Prefix.Length, StringComparison.Ordinal);
                        if (split < 0) throw new InvalidDataException("Missing journal payload.");
                        yield return new KeyValuePair<string, string>(line.Substring(Prefix.Length, split - Prefix.Length),
                            line.Substring(split + 9, line.Length - split - 10));
                    }
                }
            }
        }
    }
}
