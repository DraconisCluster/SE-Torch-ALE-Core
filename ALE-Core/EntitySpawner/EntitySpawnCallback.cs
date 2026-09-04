using Sandbox.Game.Entities;
using System.Collections.Generic;
using VRage;
using VRage.ModAPI;
using VRageMath;

namespace ALE_Core.EntitySpawner {

    public class EntitySpawnCallback {

        private int targetGridCount;

        private readonly FastResourceLock m_lock = new FastResourceLock();

        private readonly List<IMyEntity> currentGridsList = new List<IMyEntity>();

        private readonly Vector3? restoreLinearVelocity;

        public EntitySpawnCallback(int targetGridCount, Vector3? restoreLinearVelocity = null) {
            this.targetGridCount = targetGridCount;
            this.restoreLinearVelocity = restoreLinearVelocity;
        }

        /// <summary>
        /// This Method will take the newly created entity, prepare it and put
        /// it into the list of Entities waiting to be added.
        ///
        /// If we spawn in 5 Entities, this Method will be called 5 times. On the 5th time,
        /// all Entities waiting in the List (including the 5th one) will be added to the
        /// Scene.
        ///
        /// It is important to have this Method Synchronized, as Spawning in Entities is an
        /// Asynchronous task. And not Synchronizing the callback may result in lost update
        /// issues when accessing things like the list or count of entities to be added.
        ///
        /// In such case the the Entities will never be added.
        /// </summary>
        public void Call(IMyEntity ent) {

            /* Using Keens Fast Resource Lock to make sure threads arent bitching around here. */
            using (m_lock.AcquireExclusiveUsing()) {

                MyEntityManager.PrepareEntityForAdding(ent);
                currentGridsList.Add(ent);

                if (currentGridsList.Count < targetGridCount)
                    return;

                MyEntityManager.AddEntitiesToScene(currentGridsList);

                /*
                 * Restore the velocity AFTER AddSingleEntity re-activated the physics bodies.
                 * This callback runs on the game thread with exclusive physics access
                 * (CreateFromObjectBuilderParallel completes via MySandboxGame.Invoke, which
                 * is drained inside HkAccessControl exclusive), so touching Physics is safe here.
                 */
                if (restoreLinearVelocity.HasValue)
                    foreach (var entity in currentGridsList)
                        if (entity is MyCubeGrid grid)
                            EntitySpawner.RestoreVelocity(grid, restoreLinearVelocity);
            }
        }
    }
}
