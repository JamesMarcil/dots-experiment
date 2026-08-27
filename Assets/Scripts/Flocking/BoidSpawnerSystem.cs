using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace DotsFlocking
{
    [BurstCompile]
    [UpdateInGroup(typeof(InitializationSystemGroup))]
    public partial struct BoidSpawnerSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<BoidSpawner>();
            state.RequireForUpdate<BoidConfig>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);
            var random = Random.CreateFromIndex(12345);

            foreach (var (spawner, config, entity) in SystemAPI.Query<RefRO<BoidSpawner>, RefRO<BoidConfig>>().WithEntityAccess())
            {
                var instances = new NativeArray<Entity>(spawner.ValueRO.SpawnCount, Allocator.Temp);
                state.EntityManager.Instantiate(spawner.ValueRO.Prefab, instances);

                for (int i = 0; i < instances.Length; i++)
                {
                    var boidEntity = instances[i];

                    // Random position in a sphere around origin
                    float3 randomPos = random.NextFloat3Direction() * random.NextFloat(0f, spawner.ValueRO.SpawnRadius);
                    float3 randomDir = math.normalize(random.NextFloat3Direction() + new float3(0.001f, 0.001f, 0.001f));
                    float speed = random.NextFloat(config.ValueRO.MinSpeed, config.ValueRO.MaxSpeed);
                    float3 initialVelocity = randomDir * speed;

                    var transform = LocalTransform.FromPositionRotationScale(
                        randomPos,
                        quaternion.LookRotationSafe(randomDir, math.up()),
                        1.0f
                    );

                    ecb.SetComponent(boidEntity, transform);
                    ecb.AddComponent(boidEntity, new Boid
                    {
                        Velocity = initialVelocity
                    });
                }

                instances.Dispose();
                ecb.RemoveComponent<BoidSpawner>(entity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
