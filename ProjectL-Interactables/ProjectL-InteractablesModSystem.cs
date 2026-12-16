// Internal
using ProjectLInteractables.Blocks;

// External
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.Client;
using ProjectLInteractables.Items;
using Vintagestory.API.MathTools;
using Vintagestory.API.Datastructures;
using System;
using System.Collections;
using System.Collections.Generic;
using ProjectLInteractables.BlockEntities;

namespace ProjectL_Interactables;

public class ProjectL_InteractablesModSystem : ModSystem {

    public ICoreServerAPI? serverApi;
    public bool NO_RETURN = false; // Set player to spectator if true

    Dictionary<String, Vec3i> LAST_DEATH_POS = new();


    // Called on server and client
    public override void Start(ICoreAPI api) {
        base.Start(api);
        Mod.Logger.Notification("Hello from ProjectL-Interactables: " + Lang.Get(Mod.Info.ModID + ":hello"));

        // Register Blocks
        api.RegisterBlockClass(Mod.Info.ModID + ".bumper", typeof(BlockBumper));
        api.RegisterBlockClass(Mod.Info.ModID + ".ldoorblock", typeof(BlockLDoorBlock));
        api.RegisterBlockClass(Mod.Info.ModID + ".ldoorkeyhole", typeof(BlockLDoorKeyhole));
        api.RegisterBlockClass(Mod.Info.ModID + ".lfgatelock", typeof(BlockLFGateLock));
        api.RegisterBlockClass(Mod.Info.ModID + ".portal", typeof(BlockPortal));
        api.RegisterBlockClass(Mod.Info.ModID + ".lreincorporator", typeof(BlockReincorporator));
        api.RegisterBlockClass(Mod.Info.ModID + ".lreincorporatorpart", typeof(BlockReincorporatorPart));

        // Register Blocks
        api.RegisterBlockEntityClass(Mod.Info.ModID + ".lreincorporatorentity", typeof(BlockEntityReincorporator));

        // Register Items
        api.RegisterItemClass(Mod.Info.ModID + ".ldoorkey", typeof(ItemLDoorKey));
        api.RegisterItemClass(Mod.Info.ModID + ".lfkey", typeof(ItemLFKey));
        api.RegisterItemClass(Mod.Info.ModID + ".llocator", typeof(ItemLLocator));
    }

    public override void StartServerSide(ICoreServerAPI api) {
        base.StartServerSide(api);
        Mod.Logger.Notification("Hello from Interactables ready to Labyrinth!");

        serverApi = api;

        api.ChatCommands.Create("setlocator")
            .WithDescription("Configure the locator target")
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer()
            .HandleWith((args) => {
                var byEntity = args.Caller.Entity;
                AssetLocation sound = new(Mod.Info.ModID + ":sounds/effect/BipBoup");
                byEntity.World.PlaySoundAt(sound, byEntity);
                Vec3i pos = byEntity.Pos.AsBlockPos.AsVec3i;
                IPlayer byPlayer = args.Caller.Player;
                IPlayerInventoryManager inventoryManager = byPlayer.InventoryManager;


                if (inventoryManager.ActiveHotbarSlot != null) {
                    // Hotbar selected
                    ItemSlot active_slot = inventoryManager.ActiveHotbarSlot;

                    if (!active_slot.Empty && active_slot.Itemstack.Collectible is ItemLLocator) {
                        ITreeAttribute target = active_slot.Itemstack.Attributes.GetOrAddTreeAttribute("target");
                        target.SetInt("x", pos.X);
                        target.SetInt("y", pos.Y);
                        target.SetInt("z", pos.Z);

                        // To syncronize changes
                        active_slot.MarkDirty();

                        byEntity.World.Logger.Chat(Lang.Get(Mod.Info.ModID + ":locatorconfig") + $": {pos.X}, {pos.Y}, {pos.Z}");

                        return TextCommandResult.Success();
                    }
                    return TextCommandResult.Error(Lang.Get(Mod.Info.ModID + ":notlocator"));
                }

                return TextCommandResult.Error(Lang.Get(Mod.Info.ModID + ":nolocator"));
            });

        api.ChatCommands.Create("setPortal")
            .WithDescription("Configure the portal target")
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer()
            .HandleWith((args) => {
                var byEntity = args.Caller.Entity;
                AssetLocation sound = new(Mod.Info.ModID + ":sounds/effect/Pop");
                byEntity.World.PlaySoundAt(sound, byEntity);
                Vec3d pos = byEntity.Pos.XYZ;

                BlockPortal.portal_location = pos;

                return TextCommandResult.Success();
            });

        api.ChatCommands.Create("noreturn")
            .WithDescription("Debug NO_RETURN Toggle/Status/On/Off")
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer()
            .WithArgs(api.ChatCommands.Parsers.Word("mode"))
            .HandleWith((args) => {
                if (args.ArgCount != 1) {
                    return TextCommandResult.Error("Usage: /noreturn <Toggle|Status|On|Off>", "400");
                }

                string mode = (string)args[0];

                switch (mode.ToLowerInvariant()) {
                    case "toggle":
                        NO_RETURN = !NO_RETURN;
                        break;
                    case "status":
                        BroadcastNoReturnStatus();
                        break;
                    case "on":
                        NO_RETURN = true;
                        break;
                    case "off":
                        NO_RETURN = false;
                        break;
                    default:
                        return TextCommandResult.Error("Invalid option. Use Toggle, Status, On, or Off.", "400");
                }
                return TextCommandResult.Success();
            });

        api.Event.SaveGameLoaded += OnSaveGameLoading;
        api.Event.GameWorldSave += OnSaveGameSaving;
        api.Event.PlayerDeath += OnPlayerDeath;
        api.Event.PlayerRespawn += OnPlayerRespawn;

    }

    private void OnSaveGameLoading() {
        if (serverApi == null) return;

        byte[] data = serverApi.WorldManager.SaveGame.GetData("L_INTERACT");

        if (data == null || data.Length == 0) {
            return;
        }

        BitArray bits = new(data);

        NO_RETURN = bits[0];
    }

    private void OnSaveGameSaving() {
        if (serverApi == null) return;

        BitArray bits = new(8);

        // Save the values
        bits[0] = NO_RETURN;

        byte[] data = new byte[(bits.Length + 7) / 8];
        bits.CopyTo(data, 0);

        serverApi.WorldManager.SaveGame.StoreData("L_INTERACT", data);
    }

    private void OnPlayerDeath(IServerPlayer byPlayer, DamageSource damageSource) {
        BroadcastNoReturnStatus();
        if (!NO_RETURN) return;

        // Save player location
        Vec3i pos = byPlayer.Entity.Pos.AsBlockPos.AsVec3i;
        PlayerSpawnPos playerSpawnPos = new(pos.X, pos.Y, pos.Z);
        byPlayer.SetSpawnPosition(playerSpawnPos);

        // DEBUG to remove
        // serverApi?.BroadcastMessageToAllGroups(
        //     $"[ProjectL-Interactables] {byPlayer.PlayerName} has died. NO_RETURN is ENABLED.",
        //     EnumChatType.Notification
        // );

        LAST_DEATH_POS[byPlayer.PlayerName] = pos;
    }

    private void OnPlayerRespawn(IServerPlayer byPlayer) {
        if (serverApi == null || LAST_DEATH_POS == null) return;

        Vec3i? pos = LAST_DEATH_POS[byPlayer.PlayerName];

        if (pos == null) return;

        byPlayer.WorldData.CurrentGameMode = EnumGameMode.Spectator;
        byPlayer.WorldData.NoClip = true;
        byPlayer.WorldData.FreeMove = true;
        byPlayer.Entity.TeleportTo(pos.X, pos.Y, pos.Z);
        byPlayer.BroadcastPlayerData();
    }

    private void BroadcastNoReturnStatus() {
        if (serverApi == null) return;

        string status = NO_RETURN ? "ENABLED" : "DISABLED";

        serverApi.BroadcastMessageToAllGroups(
            $"[ProjectL-Interactables] NO_RETURN is {status}",
            EnumChatType.Notification
        );
    }

    public override void StartClientSide(ICoreClientAPI api) {
        base.StartClientSide(api);
        Mod.Logger.Notification("Hello from ProjectL-Interactables I hope you like traps!");

    }
}
