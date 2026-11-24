//Here are the imports for this script. Most of these will add automatically.
using System;
using ProjectLInteractables.Items;

using Vintagestory.API.Common.Entities;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

/*
* The namespace the class will be in. This is essentially the folder the script is found in.
* If you need to use the BlockBumper class in any other script, you will have to add 'using ProjectLInteractables.Blocks' to that script.
*/
namespace ProjectLInteractables.Blocks {

    /*
    * The class definition. Here, you define BlockBumper as a child of Block, which
    * means you can 'override' many of the functions within the general Block class.
    */
    internal class BlockBumper : Block {

        public enum Direction {
            North = 0, // BlockFacing.indexNORTH (-Z)
            East = 1,  // BlockFacing.indexEAST  (+X)
            South = 2, // BlockFacing.indexSOUTH (+Z)
            West = 3,  // BlockFacing.indexWEST  (-X)
            Up = 4,    // BlockFacing.indexUP    (+Y)
            Down = 5   // BlockFacing.indexDOWN  (-Y)
        }

        private float bump_multiplier = 1f;

        public override void OnLoaded(ICoreAPI api) {
            if (this.Attributes != null && this.Attributes.Exists && this.Attributes["color"].Exists) {
                string color = this.Attributes["color"].AsString("unkown");
                // TODO make different level
                switch (color.Trim().ToLower()) {
                    case "black":
                        bump_multiplier = 10f;
                        break;
                    case "green":
                        bump_multiplier = 5f;
                        break;
                    case "red":
                        bump_multiplier = 5f;
                        break;
                    default:
                        bump_multiplier = 1f;
                        break;
                }
            }
        }

        //Any code within this 'override' function will be called when a trampoline block is placed.
        public override void OnBlockPlaced(IWorldAccessor world, BlockPos blockPos, ItemStack byItemStack) {
            //Log a message to the console.
            //Perform any default logic when our block is placed.
            if (this.Attributes != null && this.Attributes.Exists && this.Attributes["color"].Exists) {
                string color = this.Attributes["color"].AsString("unkown");
                world.Api.Logger.Event("Bumper color: " + color);
            }
            base.OnBlockPlaced(world, blockPos, byItemStack);
        }

        //Any code within this 'override' function will be called when a trampoline block is broken.
        public override void OnBlockBroken(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1) {
            //Log a message to the console.
            //Perform any default logic when our block is broken (e.g., dropping the block as an item.)
            base.OnBlockBroken(world, pos, byPlayer, dropQuantityMultiplier);
        }



        public override void OnEntityCollide(IWorldAccessor world, Entity entity, BlockPos pos, BlockFacing facing, Vec3d collideSpeed, bool isImpact) {
            // Remove fall damage
            /*
            Different behavior based on color
            - Black x10 bump
            - Red x10 bump
            - Other x1 Bump
            - Green Push south
            - Maroon Push North
            - Blue Push West
            - Violet Push East
            - Yellow Push Up
            - Orange Push Down

            Bump Only on impact
            */
            if (this.Attributes != null && this.Attributes.Exists && this.Attributes["color"].Exists) {
                string color = this.Attributes["color"].AsString("unkown");

                switch (color.Trim().ToLower()) {
                    case "black":
                        if (!isImpact) return;
                        Bump(10f, entity, facing);
                        bump_multiplier = 10f;
                        break;
                    case "green":
                        Push(1f, entity, facing, Direction.South);
                        break;
                    case "maroon":
                        Push(1f, entity, facing, Direction.North);
                        break;
                    case "blue":
                        Push(1f, entity, facing, Direction.West);
                        break;
                    case "violet":
                        Push(1f, entity, facing, Direction.East);
                        break;
                    case "yellow":
                        Push(1f, entity, facing, Direction.Up);
                        break;
                    case "orange":
                        Push(1f, entity, facing, Direction.Down);
                        break;
                    case "red":
                        if (!isImpact) return;
                        Bump(5f, entity, facing);
                        break;
                    default:
                        if (!isImpact) return;
                        Bump(1f, entity, facing);
                        break;
                }
                world.Api.Logger.Event($"Bumper color: {color}, multiplier: {bump_multiplier}");
            }
        }

        private void Bump(float _mult, Entity _entity, BlockFacing _facing) {
            if (_facing.IsVertical) {
                //TODO Remove fall damage
                //TODO Make sneak bounce less EntityControls would help

                _entity.Pos.Motion.Y *= -bump_multiplier;
            }

            if (_facing.IsHorizontal) {
                if (_facing.IsAxisNS) {
                    _entity.Pos.Motion.Z *= -bump_multiplier;
                }
                else {
                    _entity.Pos.Motion.X *= -bump_multiplier;
                }
            }
        }

        private void Push(float _pow, Entity _entity, BlockFacing _facing, Direction _direction) {
            switch (_direction) {
                case Direction.Up:
                    if (_facing.Code != "down") {
                        _entity.Pos.Motion.X = 0f;
                        _entity.Pos.Motion.Z = 0f;
                    }
                    _entity.Pos.Motion.Y = _pow;
                    break;
                case Direction.Down:
                    // TODO add inability to jump
                    if (_facing.Code != "up") {
                        _entity.Pos.Motion.X = 0f;
                        _entity.Pos.Motion.Z = 0f;
                    }
                    _entity.Pos.Motion.Y = -_pow;
                    break;
                case Direction.West:
                    _entity.Pos.Motion.X = -_pow;
                    if (_facing.Code != "east") {
                        _entity.Pos.Motion.Z = 0f;
                    }
                    _entity.Pos.Motion.Y = 0f;
                    break;
                case Direction.East:
                    _entity.Pos.Motion.X = _pow;
                    if (_facing.Code != "west") {
                        _entity.Pos.Motion.Z = 0f;
                    }
                    _entity.Pos.Motion.Y = 0f;
                    break;
                case Direction.North:
                    if (_facing.Code != "south") {
                        _entity.Pos.Motion.X = 0f;
                    }
                    _entity.Pos.Motion.Y = 0f;
                    _entity.Pos.Motion.Z = -_pow;
                    break;
                case Direction.South:
                    if (_facing.Code != "north") {
                        _entity.Pos.Motion.X = 0f;
                    }
                    _entity.Pos.Motion.Y = 0f;
                    _entity.Pos.Motion.Z = _pow;
                    break;
            }
        }
    }
}
