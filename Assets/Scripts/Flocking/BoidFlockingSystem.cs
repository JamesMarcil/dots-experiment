using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace DotsFlocking
{
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct BoidFlockingSystem : ISystem
    {
        private EntityQuery m_BoidQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<BoidConfig>();
            m_BoidQuery = state.GetEntityQuery(
                ComponentType.ReadOnly<LocalTransform>(),
                ComponentType.ReadOnly<Boid>()
            );
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            int boidCount = m_BoidQuery.CalculateEntityCount();
            if (boidCount == 0) return;

            var config = SystemAPI.GetSingleton<BoidConfig>();
            float deltaTime = SystemAPI.Time.DeltaTime;

            // Extract all boid transforms and velocities for read-only neighbor lookups
            var allTransforms = m_BoidQuery.ToComponentDataArray<LocalTransform>(Allocator.TempJob);
            var allBoids = m_BoidQuery.ToComponentDataArray<Boid>(Allocator.TempJob);

            var job = new FlockingJob
            {
                AllTransforms = allTransforms,
                AllBoids = allBoids,
                Config = config,
                DeltaTime = deltaTime
            };

            state.Dependency = job.ScheduleParallel(state.Dependency);

            // Dispose arrays when job completes
            allTransforms.Dispose(state.Dependency);
            allBoids.Dispose(state.Dependency);
        }

        [BurstCompile]
        public partial struct FlockingJob : IJobEntity
        {
            [ReadOnly] public NativeArray<LocalTransform> AllTransforms;
            [ReadOnly] public NativeArray<Boid> AllBoids;
            public BoidConfig Config;
            public float DeltaTime;

            public void Execute(ref LocalTransform transform, ref Boid boid)
            {
                float3 currentPos = transform.Position;
                float3 currentVelocity = boid.Velocity;

                float3 separation = float3.zero;
                float3 alignment = float3.zero;
                float3 cohesionCenter = float3.zero;
                int neighborCount = 0;
                int separationCount = 0;

                float perceptionSq = Config.PerceptionRadius * Config.PerceptionRadius;
                float separationSq = Config.SeparationRadius * Config.SeparationRadius;

                int totalCount = AllTransforms.Length;
                for (int i = 0; i < totalCount; i++)
                {
                    float3 otherPos = AllTransforms[i].Position;
                    float3 diff = currentPos - otherPos;
                    float distSq = math.lengthsq(diff);

                    // Skip self or entities outside perception radius
                    if (distSq < 0.0001f || distSq > perceptionSq)
                        continue;

                    // Cohesion and Alignment accumulate over all perceived neighbors
                    cohesionCenter += otherPos;
                    alignment += AllBoids[i].Velocity;
                    neighborCount++;

                    // Separation applies to very close neighbors (inverse distance weighting)
                    if (distSq < separationSq)
                    {
                        float dist = math.sqrt(distSq);
                        separation += (diff / dist) * (1.0f - dist / Config.SeparationRadius);
                        separationCount++;
                    }
                }

                float3 acceleration = float3.zero;

                if (neighborCount > 0)
                {
                    // Alignment: Steer towards average velocity
                    float3 avgVelocity = alignment / neighborCount;
                    float3 alignSteer = avgVelocity - currentVelocity;
                    acceleration += alignSteer * Config.AlignmentWeight;

                    // Cohesion: Steer towards center of mass
                    float3 avgCenter = cohesionCenter / neighborCount;
                    float3 cohesionDir = avgCenter - currentPos;
                    acceleration += cohesionDir * Config.CohesionWeight;
                }

                if (separationCount > 0)
                {
                    // Separation: Steer away from crowded neighbors
                    float3 avgSeparation = separation / separationCount;
                    acceleration += avgSeparation * Config.SeparationWeight;
                }

                // Boundary containment (soft spherical boundary)
                float distFromOrigin = math.length(currentPos);
                if (distFromOrigin > Config.BoundaryRadius)
                {
                    float3 toCenter = -currentPos / distFromOrigin;
                    float boundaryFactor = (distFromOrigin - Config.BoundaryRadius) / Config.BoundaryRadius;
                    acceleration += toCenter * (boundaryFactor * Config.BoundaryWeight * Config.MaxSpeed);
                }

                // Integrate velocity
                float3 newVelocity = currentVelocity + acceleration * DeltaTime;
                float speed = math.length(newVelocity);

                if (speed > 0.001f)
                {
                    // Clamp speed within configured limits
                    speed = math.clamp(speed, Config.MinSpeed, Config.MaxSpeed);
                    newVelocity = math.normalize(newVelocity) * speed;
                }
                else
                {
                    newVelocity = math.forward() * Config.MinSpeed;
                }

                boid.Velocity = newVelocity;

                // Update position
                transform.Position += newVelocity * DeltaTime;

                // Update rotation smoothly towards direction of movement
                quaternion targetRotation = quaternion.LookRotationSafe(math.normalize(newVelocity), math.up());
                transform.Rotation = math.slerp(
                    transform.Rotation,
                    targetRotation,
                    math.clamp(Config.RotationSpeed * DeltaTime, 0f, 1f)
                );
            }
        }
    }
}
