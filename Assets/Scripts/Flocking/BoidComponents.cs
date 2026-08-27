using Unity.Entities;
using Unity.Mathematics;

namespace DotsFlocking
{
    public struct Boid : IComponentData
    {
        public float3 Velocity;
    }

    public struct BoidConfig : IComponentData
    {
        public float MinSpeed;
        public float MaxSpeed;
        public float PerceptionRadius;
        public float SeparationRadius;
        public float SeparationWeight;
        public float AlignmentWeight;
        public float CohesionWeight;
        public float BoundaryRadius;
        public float BoundaryWeight;
        public float RotationSpeed;
    }

    public struct BoidSpawner : IComponentData
    {
        public Entity Prefab;
        public int SpawnCount;
        public float SpawnRadius;
    }
}
