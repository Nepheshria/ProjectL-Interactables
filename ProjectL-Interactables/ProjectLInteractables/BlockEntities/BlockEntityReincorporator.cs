
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace ProjectLInteractables.BlockEntities {
    public class BlockEntityReincorporator : BlockEntity {

        private BlockEntityAnimationUtil? AnimUtil => GetBehavior<BEBehaviorAnimatable>()?.animUtil;
        public bool KeyRemoved { get; set; }

        public override void Initialize(ICoreAPI api) {
            base.Initialize(api);

            if (api.Side == EnumAppSide.Client) {
                AnimUtil?.InitializeAnimator(
                    "linteractables:reincorporator",
                    null,
                    null,
                    null
                );
            }
        }

        public void StartAnimation(string animCode, float speed = 1f) {
            if (Api?.Side != EnumAppSide.Client)
                return;

            AnimUtil?.StartAnimation(new AnimationMetaData {
                Animation = animCode,
                Code = animCode,
                AnimationSpeed = speed
            });
        }

        public void StopAnimation(string animCode) {
            if (Api?.Side != EnumAppSide.Client)
                return;

            AnimUtil?.StopAnimation(animCode);
        }

        public override void ToTreeAttributes(ITreeAttribute tree) {
            base.ToTreeAttributes(tree);
            tree.SetBool("keyRemoved", KeyRemoved);
        }

        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve) {
            base.FromTreeAttributes(tree, worldAccessForResolve);
            KeyRemoved = tree.GetBool("keyRemoved");
        }
    }
}
