using System.Linq;
using System.Net.Quic;
using ProjectL_Interactables;
using ProjectLInteractables.BlockEntities;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ProjectLInteractables.Blocks {

    /// <summary>
    /// The one-item placement controller. The controller is the centre block
    /// of the bottom layer; the remaining 26 cells are transparent part blocks.
    /// </summary>
    public class BlockReincorporator : Block {

        private Block? GetPartBlock(IWorldAccessor world) {
            AssetLocation partCode = new("linteractables", "lreincorporatorpart");
            return world.GetBlock(partCode);
        }

        private static void GetBasis(
                            BlockFacing face,
                            out int frontX,
                            out int frontZ,
                            out int rightX,
                            out int rightZ) {
            frontX = face.Normali.X;
            frontZ = face.Normali.Z;

            rightX = -frontZ;
            rightZ = frontX;

            // Fallback for vertical faces.
            if (frontX == 0 && frontZ == 0) {
                frontX = 0;
                frontZ = -1;
                rightX = 1;
                rightZ = 0;
            }
        }

        private static BlockPos GetPartPos(
                            BlockPos anchor,
                            int dx,
                            int dz,
                            int layer,
                            int frontX,
                            int frontZ,
                            int rightX,
                            int rightZ) {
            int x = rightX * dx - frontX * dz;
            int z = rightZ * dx - frontZ * dz;

            return anchor.AddCopy(x, layer, z);
        }

        private bool CanFit(IWorldAccessor world, BlockPos anchor, BlockSelection selection) {
            GetBasis(selection.Face,
                out int fx,
                out int fz,
                out int rx,
                out int rz
            );

            for (int dx = -1; dx <= 1; dx++) {
                for (int dz = -1; dz <= 1; dz++) {
                    for (int layer = -1; layer < 2; layer++) {
                        // Controller position.
                        if (dx == 0 && dz == 0 && layer == 0)
                            continue;

                        BlockPos pos = GetPartPos(
                            anchor, dx, dz, layer,
                            fx, fz, rx, rz);

                        Block existing =
                            world.BlockAccessor.GetBlock(pos);

                        if (existing.BlockId != 0 &&
                            existing.Replaceable < Replaceable) {
                            return false;
                        }
                    }
                }
            }

            Block atAnchor = world.BlockAccessor.GetBlock(anchor);

            return atAnchor.BlockId == 0 || atAnchor.Replaceable >= Replaceable;
        }

        public override bool CanPlaceBlock(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref string failureCode) {
            BlockPos anchor = blockSel.Position.AddCopy(blockSel.Face);

            if (GetPartBlock(world) == null) {
                failureCode = "reincorporator-part-missing";
                return false;
            }

            if (!CanFit(world, anchor, blockSel)) {
                failureCode = "reincorporator-space-occupied";
                return false;
            }

            return true;

        }

        public override bool DoPlaceBlock(
                    IWorldAccessor world,
                    IPlayer byPlayer,
                    BlockSelection blockSel,
                    ItemStack byItemStack) {
            BlockPos anchor = blockSel.Position.AddCopy(blockSel.Face);
            Block? partBlock = GetPartBlock(world);

            if (partBlock == null || !CanFit(world, anchor, blockSel)) {
                return false;
            }

            if (partBlock == null || !CanFit(world, anchor, blockSel)) {
                return false;
            }

            GetBasis(
                blockSel.Face,
                out int fx,
                out int fz,
                out int rx,
                out int rz);

            // Place the remaining 26 parts.
            for (int dx = -1; dx <= 1; dx++) {
                for (int dz = -1; dz <= 1; dz++) {
                    for (int layer = -1; layer < 2; layer++) {
                        if (dx == 1 && dz == 0 && layer == 0) {
                            // Controller: front-centre, middle layer.
                            BlockPos controllerPos = GetPartPos(
                                anchor, dx, dz, layer,
                                fx, fz, rx, rz);

                            world.BlockAccessor.SetBlock(BlockId, controllerPos);
                            continue;
                        }

                        BlockPos partPos = GetPartPos(
                            anchor, dx, dz, layer,
                            fx, fz, rx, rz);

                        world.BlockAccessor.SetBlock(
                            partBlock.BlockId,
                            partPos);
                    }
                }
            }

            return true;
        }

        // Counts how many parts exist for a particular orientation.
        private int CountParts(
            IWorldAccessor world,
            BlockPos masterPos,
            int fx,
            int fz,
            int rx,
            int rz) {
            int count = 0;

            for (int dx = -1; dx <= 1; dx++) {
                for (int dz = -1; dz <= 1; dz++) {
                    for (int layer = -1; layer < 2; layer++) {
                        if (dx == 0 && dz == 0 && layer == 0)
                            continue;

                        BlockPos pos = GetPartPos(
                            masterPos, dx, dz, layer,
                            fx, fz, rx, rz);

                        if (world.BlockAccessor.GetBlock(pos)
                            is BlockReincorporatorPart) {
                            count++;
                        }
                    }
                }
            }

            return count;
        }

        // Finds the most likely orientation from the existing parts.
        private void GetStoredLayout(
            IWorldAccessor world,
            BlockPos masterPos,
            out int frontX,
            out int frontZ,
            out int rightX,
            out int rightZ) {
            int[,] directions = {
                { 0, -1 },
                { 0, 1 },
                { -1, 0 },
                { 1, 0 }
            };

            int bestCount = -1;

            frontX = 0;
            frontZ = -1;
            rightX = 1;
            rightZ = 0;

            for (int i = 0; i < 4; i++) {
                int fx = directions[i, 0];
                int fz = directions[i, 1];

                int rx = -fz;
                int rz = fx;

                int count = CountParts(
                    world, masterPos,
                    fx, fz, rx, rz);

                if (count > bestCount) {
                    bestCount = count;
                    frontX = fx;
                    frontZ = fz;
                    rightX = rx;
                    rightZ = rz;
                }
            }
        }

        internal void RemoveParts(
            IWorldAccessor world,
            BlockPos masterPos) {
            GetStoredLayout(
                world, masterPos,
                out int fx,
                out int fz,
                out int rx,
                out int rz);

            for (int dx = -2; dx <= 0; dx++) {
                for (int dz = -1; dz <= 1; dz++) {
                    for (int layer = -1; layer < 2; layer++) {
                        if (dx == 1 && dz == 0 && layer == 0)
                            continue;

                        BlockPos partPos = GetPartPos(
                            masterPos, dx, dz, layer,
                            fx, fz, rx, rz);

                        if (world.BlockAccessor.GetBlock(partPos)
                            is BlockReincorporatorPart) {
                            world.BlockAccessor.SetBlock(0, partPos);
                        }
                    }
                }
            }
        }

        public override void OnBlockBroken(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1) {
            RemoveParts(world, pos);

            base.OnBlockBroken(
                world, pos, byPlayer, dropQuantityMultiplier);
        }

        private const float InteractionDuration = 1.0f;

        private BlockEntityReincorporator? FindControllerEntity(IWorldAccessor world, BlockPos pos) {
            // Check directly first (in case player clicked the controller block itself)
            BlockEntityReincorporator? directBe = GetBlockEntity<BlockEntityReincorporator>(pos);
            if (directBe != null) return directBe;

            GetStoredLayout(world, pos, out int fx, out int fz, out int rx, out int rz);

            for (int dx = -2; dx <= 0; dx++) {
                for (int dz = -1; dz <= 1; dz++) {
                    for (int layer = -1; layer < 2; layer++) {
                        BlockPos partPos = GetPartPos(pos, dx, dz, layer, fx, fz, rx, rz);
                        BlockEntityReincorporator? trygetEntity = GetBlockEntity<BlockEntityReincorporator>(partPos);
                        if (trygetEntity != null) return trygetEntity;
                    }
                }
            }
            return null;
        }

        // Player can only interact with empty hand
        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel) {
            // Only interact with an empty hand.
            if (!byPlayer.InventoryManager.ActiveHotbarSlot.Empty)
                return false;

            // Player can only do this once
            ProjectL_InteractablesModSystem mod_core = api.ModLoader.GetModSystem<ProjectL_InteractablesModSystem>();
            if (mod_core.NO_RETURN)
                return false;

            BlockEntityReincorporator? be = FindControllerEntity(world, blockSel.Position);
            if (be == null || be.KeyRemoved)
                return false;

            be.StartAnimation("remove_key", 1.0f);
            return true;
        }

        public override bool OnBlockInteractStep(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel) {
            // Keep interacting until the required duration.
            // Returning false ends the interaction successfully.
            return secondsUsed < InteractionDuration;
        }

        public override bool OnBlockInteractCancel(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, EnumItemUseCancelReason cancelReason) {
            BlockEntityReincorporator? be = FindControllerEntity(world, blockSel.Position);

            // Do NOT rewind if the duration was reached or the key is already marked removed
            if (secondsUsed >= InteractionDuration || (be != null && be.KeyRemoved)) {
                return true;
            }

            be?.StopAnimation("remove_key");
            return true;
        }

        public override void OnBlockInteractStop(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel) {
            if (secondsUsed < InteractionDuration)
                return;

            BlockEntityReincorporator? be = FindControllerEntity(world, blockSel.Position);
            be?.KeyRemoved = true; // Sets on BOTH client and server immediately so client won't rewind

            if (world.Side != EnumAppSide.Server)
                return;

            be?.MarkDirty(true); // Syncs KeyRemoved to all clients and saves to disk

            // Give player key
            ItemStack finalKey = new(world.GetItem(new AssetLocation("linteractables", "lfkey")));
            byPlayer.InventoryManager.TryGiveItemstack(finalKey);

            ProjectL_InteractablesModSystem mod_core = api.ModLoader.GetModSystem<ProjectL_InteractablesModSystem>();

            mod_core.NO_RETURN = true;

            mod_core.serverApi?.BroadcastMessageToAllGroups(
                $"You hear a message in your head: The reincorporator has been disabled there is no going back.",
                EnumChatType.Notification
            );

            return;
        }

        // TODO Interact with the animation. On animation end give the player the key and set the NO_RETURN to true. Can't interact again once done.
        // When you stop mid animation the progress is reset.
    }

    public class BlockReincorporatorPart : Block {
        private BlockReincorporator? FindMaster(
            IWorldAccessor world,
            BlockPos partPos,
            out BlockPos masterPos) {
            int[,] directions =
            {
                    { 0, -1 },
                    { 0, 1 },
                    { -1, 0 },
                    { 1, 0 }
                };

            // Search all four possible horizontal orientations.
            for (int i = 0; i < 4; i++) {
                int fx = directions[i, 0];
                int fz = directions[i, 1];

                int rx = -fz;
                int rz = fx;

                for (int dx = -1; dx <= 1; dx++) {
                    for (int dz = -1; dz <= 1; dz++) {
                        for (int layer = -1; layer < 2; layer++) {
                            // The controller is not a part.
                            if (dx == 1 && dz == 0 && layer == 0)
                                continue;

                            int offsetX = rx * dx - fx * dz;
                            int offsetZ = rz * dx - fz * dz;

                            BlockPos candidatePos =
                                partPos.AddCopy(
                                    -offsetX - 1,
                                    -layer,
                                    -offsetZ);

                            Block candidate =
                                world.BlockAccessor.GetBlock(candidatePos);

                            if (candidate is BlockReincorporator master) {
                                masterPos = candidatePos;
                                return master;
                            }
                        }
                    }
                }
            }

            masterPos = null!;
            return null;
        }

        public override void OnBlockBroken(
            IWorldAccessor world,
            BlockPos pos,
            IPlayer byPlayer,
            float dropQuantityMultiplier = 1) {
            BlockReincorporator? master =
                FindMaster(world, pos, out BlockPos masterPos);

            if (master == null) {
                // Orphaned part: remove without dropping an item.
                world.BlockAccessor.SetBlock(0, pos);
                return;
            }

            master.RemoveParts(world, masterPos);

            // Only the controller produces the machine drop.
            master.SpawnDropsAndRemoveBlock(
                world,
                masterPos,
                byPlayer,
                dropQuantityMultiplier);
        }
    }
}
