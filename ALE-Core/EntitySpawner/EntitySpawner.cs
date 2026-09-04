using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using System.Collections.Generic;
using VRage.ObjectBuilders;
using VRageMath;

namespace ALE_Core.EntitySpawner {

    public class EntitySpawner {

        /// <summary>
        /// Adds a collection of ObjectBuilders off game Thread in a parallel manner.
        /// Makes sure subgrids keep properly attached to their parents and things like
        /// Velocities are being reset to zero to not cause any issues later on.
        ///
        /// If restoreLinearVelocity is set the given velocity is put back on the grids
        /// after they were added to the scene.
        /// </summary>
        public static void SpawnInGridsPareallel(ICollection<MyObjectBuilder_EntityBase> grids, Vector3? restoreLinearVelocity = null) {

            /*
             * Remap the OBs so that Subgrids are still phsically
             * attached to their parents after adding with a new ID
             */
            MyAPIGateway.Entities.RemapObjectBuilderCollection(grids);

            EntitySpawnCallback callback = new EntitySpawnCallback(grids.Count, restoreLinearVelocity);

            foreach (var ObGrid in grids)
                MyAPIGateway.Entities.CreateFromObjectBuilderParallel(ObGrid, false, callback.Call);
        }

        /// <summary>
        /// Adds a collection of ObjectBuilders on game Thread in a sequential manner.
        /// Simulation Speed will suffer on huge grids.
        /// Makes sure subgrids keep properly attached to their parents and things like
        /// Velocities are being reset to zero to not cause any issues later on.
        ///
        /// If restoreLinearVelocity is set the given velocity is put back on the grids
        /// after they were added to the scene.
        /// </summary>
        public static void SpawnInGridsSequential(ICollection<MyObjectBuilder_EntityBase> grids, Vector3? restoreLinearVelocity = null) {

            /*
             * Remap the OBs so that Subgrids are still phsically
             * attached to their parents after adding with a new ID
             */
            MyAPIGateway.Entities.RemapObjectBuilderCollection(grids);

            foreach (var ObGrid in grids) {

                if (MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(ObGrid) is MyCubeGrid grid) {

                    /*
                     * The sequential game API does not run through AddSingleEntity, so the
                     * Disconnection Checks have to be paused here the same way the parallel
                     * path does it, otherwise subgrids may fall apart.
                     */
                    grid.DetectDisconnectsAfterFrame();

                    RestoreVelocity(grid, restoreLinearVelocity);
                }
            }
        }

        /// <summary>
        /// Restores the travel speed on a freshly added grid. Angular velocity is
        /// intentionally left at zero (the same way the game pastes grids) and static
        /// grids never carry velocity. The value is clamped to the engines maximum,
        /// matching MyCubeGrid.Init and the vanilla paste path.
        /// </summary>
        internal static void RestoreVelocity(MyCubeGrid grid, Vector3? linearVelocity) {

            if (!linearVelocity.HasValue || grid.Physics == null || grid.IsStatic)
                return;

            Vector3 velocity = linearVelocity.Value;
            Vector3.ClampToSphere(ref velocity, grid.Physics.GetMaxRelaxedLinearVelocity());

            grid.Physics.LinearVelocity = velocity;
            grid.Physics.AngularVelocity = Vector3.Zero;
        }
    }
}
