using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace DotsFlocking
{
    public class BoidSpawnerAuthoring : MonoBehaviour
    {
        [Header("Spawn Settings")]
        public GameObject boidPrefab;
        public int spawnCount = 500;
        public float spawnRadius = 25f;

        [Header("Movement & Speed")]
        public float minSpeed = 2f;
        public float maxSpeed = 8f;
        public float rotationSpeed = 5f;

        [Header("Flocking Radii")]
        public float perceptionRadius = 5f;
        public float separationRadius = 1.5f;

        [Header("Flocking Weights")]
        public float separationWeight = 1.5f;
        public float alignmentWeight = 1.0f;
        public float cohesionWeight = 1.0f;

        [Header("Boundary")]
        public float boundaryRadius = 30f;
        public float boundaryWeight = 2.0f;

        public class Baker : Baker<BoidSpawnerAuthoring>
        {
            public override void Bake(BoidSpawnerAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.None);

                if (authoring.boidPrefab != null)
                {
                    AddComponent(entity, new BoidSpawner
                    {
                        Prefab = GetEntity(authoring.boidPrefab, TransformUsageFlags.Dynamic),
                        SpawnCount = authoring.spawnCount,
                        SpawnRadius = authoring.spawnRadius
                    });
                }

                AddComponent(entity, new BoidConfig
                {
                    MinSpeed = authoring.minSpeed,
                    MaxSpeed = authoring.maxSpeed,
                    PerceptionRadius = authoring.perceptionRadius,
                    SeparationRadius = authoring.separationRadius,
                    SeparationWeight = authoring.separationWeight,
                    AlignmentWeight = authoring.alignmentWeight,
                    CohesionWeight = authoring.cohesionWeight,
                    BoundaryRadius = authoring.boundaryRadius,
                    BoundaryWeight = authoring.boundaryWeight,
                    RotationSpeed = authoring.rotationSpeed
                });
            }
        }
    }
}
