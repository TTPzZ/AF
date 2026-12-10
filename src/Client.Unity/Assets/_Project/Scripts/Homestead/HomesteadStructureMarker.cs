using System;
using AF.Shared.Enums;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class HomesteadStructureMarker : MonoBehaviour
    {
        public Guid StructureId { get; set; }
        public HomesteadStructureType StructureType { get; set; }
        public int GridX { get; set; }
        public int GridY { get; set; }
        public int RotationDegrees { get; set; }
        public int? LinkedPlotIndex { get; set; }
    }
}
