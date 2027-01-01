using System;
using UnityEngine;

namespace Uptime.Connections
{
    [Serializable]
    public sealed class NodeResources
    {
        [SerializeField] private NodeView view;
        [SerializeField, Min(0f)] private float loadCapacity = 10f;
        [SerializeField, Min(0f)] private float baselineLoad;

        [NonSerialized] private float requestedByConnections;
        [NonSerialized] private float allocatedToConnections;
        [NonSerialized] private float requestedByInfections;
        [NonSerialized] private float allocatedToInfections;
        [NonSerialized] private float requestedByDefense;
        [NonSerialized] private float allocatedToDefense;
        [NonSerialized] private float capacityMultiplier = 1f;

        public NodeView View => view;
        public float BaseLoadCapacity => Mathf.Max(0f, loadCapacity);
        public float LoadCapacity => BaseLoadCapacity * (capacityMultiplier <= 0f ? 1f : capacityMultiplier);
        public float BaselineLoad => Mathf.Clamp(baselineLoad, 0f, LoadCapacity);
        public float ConnectionRequestedLoad => requestedByConnections;
        public float ConnectionAllocatedLoad => allocatedToConnections;
        public float InfectionRequestedLoad => requestedByInfections;
        public float InfectionAllocatedLoad => allocatedToInfections;
        public float DefensiveRequestedLoad => requestedByDefense;
        public float DefensiveAllocatedLoad => allocatedToDefense;
        public float MaintenanceRequestedLoad { get; private set; }
        public float MaintenanceAllocatedLoad { get; private set; }
        internal void SetMaintenanceUsage(float requested, float allocated)
        { MaintenanceRequestedLoad = requested; MaintenanceAllocatedLoad = allocated; }
        public float RequestedLoad => MaintenanceRequestedLoad + BaselineLoad + requestedByInfections + requestedByDefense + requestedByConnections;
        public float AllocatedLoad => MaintenanceAllocatedLoad + BaselineLoad + allocatedToInfections + allocatedToDefense + allocatedToConnections;

        public NodeResources(NodeView node, float capacity, float baseline = 0f)
        {
            view = node;
            loadCapacity = capacity;
            baselineLoad = baseline;
            ClampToCapacity();
        }

        internal void ClearConnectionUsage()
        {
            requestedByConnections = 0f;
            allocatedToConnections = 0f;
        }

        internal void SetInfectionUsage(float requested, float allocated)
        {
            requestedByInfections = requested;
            allocatedToInfections = allocated;
        }

        internal void SetDefensiveUsage(float requested, float allocated)
        {
            requestedByDefense = requested;
            allocatedToDefense = allocated;
        }

        internal void AddUsage(float requested, float allocated)
        {
            requestedByConnections += requested;
            allocatedToConnections += allocated;
        }

        internal void ClampToCapacity()
        {
            loadCapacity = BaseLoadCapacity;
            baselineLoad = BaselineLoad;
        }

        internal void SetCapacityMultiplier(float multiplier) =>
            capacityMultiplier = Mathf.Max(1f, multiplier);
    }

    // Physical links still define routes and visual lanes, but carry no LOAD cost.
    [Serializable]
    public sealed class PhysicalLinkReference
    {
        [SerializeField] private PhysicalLinkView view;
        public PhysicalLinkView View => view;
        public PhysicalLinkReference(PhysicalLinkView link) { view = link; }
    }
}
