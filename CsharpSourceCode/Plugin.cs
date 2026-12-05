using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Framework;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DressmakerArchipelago;
[BepInDependency("yuu.dressmaker.mods")]

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;
    internal static ArchipelagoSession session;
    internal static UnlockItems unlocker = new UnlockItems();
    internal static int saveSlot;
    internal static bool isCorrectServer = true;
    internal static PlayerJson playerJson;
    internal static bool openingConnection;
    private bool keepRetrying = true;
    internal static bool isConnected = false;
    internal float timeSinceLastConnectionAttempt = -999f;
    private bool isRetry = false;
    private ConfigEntry<string> serverAddress;
    private ConfigEntry<string> slotName;
    private ConfigEntry<string> password;
    public static ConfigEntry<bool> showCheckmarks;

    private void Awake()
    {
        showCheckmarks = Config.Bind("Appearance", "ShowCheckmarks", true,
            "Visibility setting for turning off the green checkmarks on game (values true/false) \n Requires a restart.");
        serverAddress = Config.Bind("Connection", "Server", "YourServerHere",
            "Server address and port (e.g. archipelago.gg:38281)");
        slotName = Config.Bind("Connection", "SlotName", "YourNameHere",
            "the 'name:' in your YAML");
        password = Config.Bind("Connection", "Password", "",
            "Room password. Leave empty if there is none");
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
        Harmony harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        try
        {
            harmony.PatchAll();
        }
        catch (System.Exception ex)
        {
            Logger.LogError(ex.Message);
            Logger.LogError("Archipelago mod broken, crashing to avoid save corruption");

            throw;
        }

    }
    private void Update()
    {
        if (SceneManager.GetActiveScene().name.Equals("TitleScreen"))
        {
            if (isConnected)
            {
                session.Socket.DisconnectAsync();
                isConnected = false;
            }
            UnlockItems.isLoaded = false;
            ProgressLabel.currentScene = null;
            LocationChecks.progressString = string.Empty;
            Plugin.saveSlot = -1;
            isCorrectServer = true;
            return;
        }

        // This might be useless since title screen already does the return, but it doesn't hurt to
        // keep it here just in case. isLoaded is set to true when the FrontDesk is the current scene.
        if (!UnlockItems.isLoaded) return;

        // Resets on title screen if this happens
        if (!isCorrectServer) return;

        if (!isConnected && keepRetrying)
        {
            Login();
            return;
        }

        // as long as all those other ifs don't pass, these will be called every frame.

        UnlockItems.UnlockQueue();
        MessageNotifications.ShowPending();
        LocationChecks.DressLocationCheck();
        ProgressLabel.Update();

    }
    //God this method is such a mess. Makes me want to throw up for real for real
    private async void Login()
    {
        var timeDif = Time.realtimeSinceStartup - timeSinceLastConnectionAttempt;
        if (timeDif < 5f || openingConnection == true)
        {
            return;
        }
        timeSinceLastConnectionAttempt = Time.realtimeSinceStartup;
        openingConnection = true;

        session = ArchipelagoSessionFactory.CreateSession(serverAddress.Value.Trim(), 38281);
        session.Items.ItemReceived += unlocker.ItemReceived;
        session.MessageLog.OnMessageReceived += MessageNotifications.OnMessageReceived;
        LoginResult login;
        try
        {
            await session.ConnectAsync();
            login = await session.LoginAsync("Dressmaker", slotName.Value.Trim(), ItemsHandlingFlags.AllItems, password: password.Value);

        }
        catch (System.Exception ex)
        {
            Plugin.Logger.LogError(ex.Message);
            SingletonBehaviour<NotificationHandler>.Instance.ShowNotification("Could not connect to archipelago");

            Logger.LogError("Connection attempt failed");
            isConnected = false;
            openingConnection = false;
            isRetry = true;
            return;
        }
        finally
        {
            openingConnection = false;
        }
        // Bad log in
        if (!login.Successful)
        {
            SingletonBehaviour<NotificationHandler>.Instance.ShowNotification("Could not connect to archipelago");
            await session.Socket.DisconnectAsync();
            Logger.LogError("Connection error: bad log in");
            isConnected = false;
            openingConnection = false;

            return;
        }
        //Good login
        isRetry = false;
        session.Socket.SocketClosed += closedConnection;
        // Bad seed, currently means it doesnt try reconnecting until you go to title screen and open another save
        if (playerJson.seed != session.RoomState.Seed && !playerJson.seed.IsNullOrEmpty())
        {
            SingletonBehaviour<NotificationHandler>.Instance.ShowNotification("Wrong archipelago server. Archipelago progress will not be saved.");
            Logger.LogError("playerJson.seed does not match the server's seed");
            isCorrectServer = false;
            return;
        }
        // Checked before saving, so the save isn't tied to it
        if (!SlotData.Load(((LoginSuccessful)login).SlotData))
        {
            SingletonBehaviour<NotificationHandler>.Instance.ShowNotification(
                "This seed was made with an older Dressmaker apworld. Please generate a new one.");
            Logger.LogError("Outdated seed: slot data is missing settings");
            isCorrectServer = false;
            await session.Socket.DisconnectAsync();
            return;
        }
        playerJson.seed = session.RoomState.Seed;
        playerJson.SaveFile();
        Logger.LogInfo("Connection Success!");
        SingletonBehaviour<NotificationHandler>.Instance.ShowNotification("Connected to archipelago");
        isConnected = true;

        GetLocations();
        LocationChecks.CheckCompletion();
        await FindReachedLocations();

    }

    private static async System.Threading.Tasks.Task FindReachedLocations()
    {
        LocationChecks.prestigeLevel = PlayerProgress.Current.PrestigeLevel;
        await LocationChecks.PrestigeLocationCheck();

        List<long> locations = new List<long>();
        foreach (string locationCheck in playerJson.allLocationsReached)
        {
            if (LocationChecks.allLocations.TryGetValue(locationCheck, out long locationID))
            {
                locations.Add(locationID);
            }
            Plugin.Logger.LogInfo("Added check for " + locationCheck);
        }
        if (locations.Count > 0)
        {
            await Plugin.session.Locations.CompleteLocationChecksAsync(locations.ToArray());
        }
        Plugin.Logger.LogInfo(LocationChecks.allLocations.Count + " Locations");
    }

    private static void GetLocations()
    {
        LocationChecks.allLocations.Clear();
        LocationChecks.commissionLocations.Clear();
        foreach (long id in Plugin.session.Locations.AllLocations)
        {
            string itemName = "";

            string fullName = Plugin.session.Locations.GetLocationNameFromId(id, "Dressmaker");
            if (fullName.Contains("/"))
            {
                itemName = fullName.Substring(fullName.LastIndexOf('/') + 1);
            }
            else
            {
                itemName = fullName;
            }
            LocationChecks.allLocations[itemName] = id;

            if (fullName.StartsWith("Complete Story Quest: ") || fullName.StartsWith("Complete Pigeon Quest: "))
            {
                LocationChecks.commissionLocations.Add(itemName);
            }
            else if (fullName.Equals("Complete Final Commission"))
            {
                // The game calls the final commission FinalQuest
                LocationChecks.allLocations["FinalQuest"] = id;
                LocationChecks.commissionLocations.Add("FinalQuest");
            }
        }
    }

    private void closedConnection(string reason)
    {
        isConnected = false;
    }

    private void OnGUI()
    {
        if (isRetry && keepRetrying)
        {
            if (GUI.Button(new Rect(10, 100, 170, 30), "Stop attempting connection"))
            {
                keepRetrying = false;
            }
        }

    }


    internal static Dictionary<string, float> getTags(GarmentComponent garment)
    {
        var _addTagDict = new Dictionary<string, float>();
        foreach (TagWeight additiveTag in garment.additiveTags)
        {
            if (additiveTag.weight != 0f)
            {
                _addTagDict.TryAdd(additiveTag.tag.GetName(), additiveTag.weight);
            }
        }

        return _addTagDict;
    }
    internal static Dictionary<string, float> getTags(Fabric fabric)
    {
        var _addTagDict = new Dictionary<string, float>();
        foreach (TagWeight additiveTag in fabric.tagWeights)
        {
            if (additiveTag.weight != 0f)
            {
                _addTagDict.TryAdd(additiveTag.tag.GetName(), additiveTag.weight);
            }
        }

        return _addTagDict;
    }
}



