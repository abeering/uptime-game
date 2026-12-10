# BUSINESS SYSTEM – RUN VARIATION DESIGN

## OVERVIEW

Businesses define the **context of a run**.

They are not just flavor—they:
- Create immediate identity
- Bias player strategy
- Introduce unique pressures and failure modes

---

# DESIGN GOALS

Each business should:

1. Create a distinct gameplay feel
2. Push the player toward specific upgrade categories
3. Introduce unique stress and failure conditions

---

# CORE DESIGN PATTERN

Each business defines:

## 1. What Matters Most
- Speed?
- Accuracy?
- Uptime?
- Containment?

## 2. What Fails Hardest
- Latency?
- Overload?
- Infection?
- Misclassification?

## 3. What Feels Stressful
- Chaos?
- Uncertainty?
- Fragility?
- Scale?

---

# COMPANY TRAFFIC RHYTHM / CONNECTION SHAPE (EXPLORATORY)

Companies can feel different because their **normal connections behave differently**, not just because they have different stakes, threats, or failure conditions. In Connections, the shape and rhythm of everyday traffic could be a major part of company identity.

Preserved from [PR #121](https://github.com/abeering/uptime-game/pull/121). The current ecommerce prototype already has [independent business demand](../Connections/connections-independent-business-demand-v0.md) and [Company Operations circumstances/events](../Connections/connections-procedural-shift-v0.md), including a modest Small catalog. That is a starting example, not a completed multi-company system. Future business circumstances may change frequency, PURPOSE distribution, intensity or directed batches; those business choices remain separate from hostile scheduling and must not automatically compensate for network performance. Individual request importance remains separate from operator API preference.

Possible examples (not fixed rules):
- **E-commerce:** A varied but relatively straightforward mix of connections and operation arcs, like the current prototype baseline.
- **Financial system:** Lots of short-lived connections and rapid turnover, creating a different tempo for observation and response.
- **Data processing / enterprise workflows:** Fewer, longer-lived connections with many sequential operations per connection.
- **Media streaming:** Long-lived connections with sustained LOAD, where keeping flows running matters more than managing constant arrivals.

Knobs to explore include connection arrival rate and burstiness, lifetime, number and mix of operations, and LOAD / WORK patterns. The goal is for each company's network to have a distinct **visual and gameplay feel even before attacks begin**. These are examples to revisit, not settled archetypes or implementation requirements.

---

# TEACHING LEGITIMATE TRAFFIC SACRIFICE (EXPLORATORY)

December 9, 2026 — Run V0 playtest observation. At high congestion, the operator discovered that `load api` could identify expensive non-IMPORTANT legitimate connections worth killing to free capacity for the remaining work. This is a meaningful operational decision, not merely a failed threat investigation.

**Teach early that KILL is a traffic-management tool as well as a defense against hostile connections.** A legitimate connection is not necessarily worth preserving at all costs. Deliberately accepting one ordinary business failure can be preferable to allowing congestion to cause several failures, lose IMPORTANT work, or end employment. Preserve the ordinary failure cost and foregone CREDIT of a killed legitimate job; this is a trade-off, not a free cancellation or an instruction to routinely kill benign traffic.

A possible first-company onboarding moment:

- Introduce an intentionally irritating, comically pointless but genuinely legitimate PURPOSE (e.g. "Historical Spreadsheet Formatting" or "Executive Dashboard Color Recalculation"). Establish enough company context that the player already resents the waste of resources.
- This particular PURPOSE is never IMPORTANT, but consumes substantial LOAD. Give the player a readable, manageable situation where it competes with more worthwhile business work and killing it is a reasonable, demonstrably beneficial response.
- Let the player see the released capacity and recovery of the surviving work through the existing network and diagnostic tools. No new cancellation command or special immunity from failure accounting is needed.
- A truthful reactive IM from Ted in Accounting could acknowledge the cancellation: "wtf?" The joke is that a disgruntled employee's priorities need not align with the operator's priorities. This can teach both traffic triage and the company's personality.

The PURPOSE names, exact scenario, timing, and dialogue are illustrative, not finalized content. This is a future company-content / onboarding idea; it does not require an additional importance tier, changes to CREDIT or failure accounting, or implementation during Run V0. See also [communications as a soft tutorial and human feedback layer](notifications.md).

---

# BUSINESS CONCEPTS

## 1. High-Frequency Trading Firm
> “Milliseconds matter.”

### Characteristics:
- Extreme sensitivity to latency
- Priority traffic must not be delayed

### Pressure:
- Speed and timing precision

### Pushes Toward:
- Traffic Control / Throughput
- Command Layer

### Punishes:
- Slow systems
- Over-analysis

---

## 2. Social Media Platform
> “Chaos at scale.”

### Characteristics:
- Massive traffic volume
- Sudden unpredictable spikes
- Mixed traffic quality

### Pressure:
- Overload and congestion

### Pushes Toward:
- Traffic Control
- Automation

### Punishes:
- Manual micromanagement
- Precision-only builds

---

## 3. Hospital Network
> “Some things cannot fail.”

### Characteristics:
- Critical nodes must never go down
- Lower volume, high stakes

### Pressure:
- Catastrophic failure risk

### Pushes Toward:
- Containment
- Recovery / Resilience

### Punishes:
- Aggression
- Risk-taking

---

## 4. Cloud Hosting Provider
> “Everything depends on you.”

### Characteristics:
- Many services sharing infrastructure
- Cascading failure potential

### Pressure:
- System-wide instability

### Pushes Toward:
- Segmentation
- Traffic Control

### Punishes:
- Centralized weak points

---

## 5. Government Intelligence Agency
> “Know before you act.”

### Characteristics:
- Hidden and deceptive threats
- False signals

### Pressure:
- Uncertainty

### Pushes Toward:
- Visibility / Intelligence

### Punishes:
- Blind blocking
- Overreaction

---

## 6. E-Commerce Platform
> “Peak traffic at the worst time.”

### Characteristics:
- Predictable traffic surges
- Revenue tied to uptime

### Pressure:
- Burst scaling

### Pushes Toward:
- Traffic Control
- Temporary Infrastructure

### Punishes:
- Under-prepared systems

---

## 7. IoT Smart City Grid
> “Too many weak points.”

### Characteristics:
- Many distributed devices
- Large attack surface

### Pressure:
- Distributed failures

### Pushes Toward:
- Containment
- Automation

### Punishes:
- Centralized control

---

## 8. Media Streaming Service
> “Keep it smooth.”

### Characteristics:
- Continuous high bandwidth usage
- Quality-sensitive delivery

### Pressure:
- Sustained load

### Pushes Toward:
- Flow optimization

### Punishes:
- Bottlenecks

---

## 9. Cybersecurity Firm
> “You are the target.”

### Characteristics:
- Constant aggressive attacks
- High threat frequency

### Pressure:
- Continuous assault

### Pushes Toward:
- Interdiction
- Intelligence

### Punishes:
- Passive builds

---

## 10. Legacy Enterprise System
> “Everything is fragile.”

### Characteristics:
- Slow, brittle infrastructure
- Limited flexibility

### Pressure:
- System fragility

### Pushes Toward:
- Recovery / Resilience
- Careful control

### Punishes:
- High-speed aggressive play

---

# BALANCE RULE

Each business should:
- Favor 2–3 upgrade categories
- Punish 1–2 categories

This creates:
> Natural strategic direction without forcing builds

---

# DESIGN INSIGHT

> Businesses act as the **run archetype selector**

Before upgrades are chosen:
- The player is already nudged toward certain strategies

---

# SUMMARY TABLE

| Business | Gameplay Feel | Core Stress |
|----------|-------------|------------|
| Trading Firm | Fast, precise | Latency |
| Social Platform | Overwhelming | Volume |
| Hospital | Tense, careful | Critical failure |
| Intelligence | Uncertain | Ambiguity |
| Cloud | Systemic | Cascading failure |
| IoT Grid | Fragmented | Distributed risk |

---

# NEXT STEP

- Select 3 businesses
- Simulate full runs for each
- Validate that gameplay feels meaningfully different