using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FishNet.Managing;
using FishNet.Transporting.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Qos;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

public class RelayConnector : MonoBehaviour
{
    [SerializeField] private int maxClients = 1;
    [SerializeField] private string connectionType = "dtls";
    [SerializeField] private ushort localPort = 7770;

    private NetworkManager manager;
    private UnityTransport transport;
    private Task signInTask;

    public string JoinCode { get; private set; } = "";
    public string Status { get; private set; } = "";
    public bool Busy { get; private set; }
    public string Region { get; private set; } = "";

    private static async Task<string> FindBestRegion()
    {
        try
        {
            IList<IQosResult> results = await QosService.Instance.GetSortedQosResultsAsync("relay", null);
            if (results != null && results.Count > 0)
            {
                Debug.Log("Relay region " + results[0].Region + " " + results[0].AverageLatencyMs + " ms");
                return results[0].Region;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Relay region lookup failed, using default: " + e.Message);
        }
        return null;
    }

    private void Awake()
    {
        manager = GetComponent<NetworkManager>();
        transport = GetComponent<UnityTransport>();
    }

    public async void HostOnline()
    {
        if (!BeginOperation("Creating game..."))
            return;
        try
        {
            await EnsureSignedIn();
            Status = "Finding closest server...";
            string region = await FindBestRegion();
            Status = "Creating game...";
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxClients, region);
            string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            transport.SetRelayServerData(allocation.ToRelayServerData(connectionType));
            manager.ServerManager.StartConnection();
            manager.ClientManager.StartConnection();
            JoinCode = code;
            Region = allocation.Region;
            Status = "Share this code with your friend";
        }
        catch (Exception e)
        {
            Fail(e);
        }
        Busy = false;
    }

    public async void JoinOnline(string code)
    {
        code = (code ?? "").Trim().ToUpperInvariant();
        if (code.Length == 0)
        {
            Status = "Enter a join code";
            return;
        }
        if (!BeginOperation("Joining " + code + "..."))
            return;
        try
        {
            await EnsureSignedIn();
            JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(code);
            transport.SetRelayServerData(allocation.ToRelayServerData(connectionType));
            manager.ClientManager.StartConnection();
            JoinCode = code;
            Status = "Code " + code;
        }
        catch (Exception e)
        {
            Fail(e);
        }
        Busy = false;
    }

    public void HostLocal()
    {
        if (!BeginOperation("Hosting on local network"))
            return;
        transport.SetConnectionData("127.0.0.1", localPort, "0.0.0.0");
        manager.ServerManager.StartConnection();
        manager.ClientManager.StartConnection();
        JoinCode = "";
        Busy = false;
    }

    public void JoinLocal(string address)
    {
        address = string.IsNullOrWhiteSpace(address) ? "127.0.0.1" : address.Trim();
        ushort port = localPort;
        int colon = address.LastIndexOf(':');
        if (colon >= 0)
        {
            ushort parsed;
            if (!ushort.TryParse(address.Substring(colon + 1), out parsed) || parsed == 0)
            {
                Status = "Invalid port";
                return;
            }
            port = parsed;
            address = address.Substring(0, colon);
            if (address.Length == 0)
                address = "127.0.0.1";
        }
        if (!BeginOperation("Joining " + address + ":" + port))
            return;
        transport.SetConnectionData(address, port);
        manager.ClientManager.StartConnection();
        JoinCode = "";
        Busy = false;
    }

    public void Stop()
    {
        if (manager.ClientManager.Started)
            manager.ClientManager.StopConnection();
        if (manager.ServerManager.Started)
            manager.ServerManager.StopConnection(true);
        JoinCode = "";
        Status = "";
    }

    private bool BeginOperation(string status)
    {
        if (Busy || manager == null || transport == null)
            return false;
        Busy = true;
        Status = status;
        return true;
    }

    private void Fail(Exception e)
    {
        Debug.LogException(e);
        Status = "Failed: " + e.Message;
        JoinCode = "";
    }

    private Task EnsureSignedIn()
    {
        if (signInTask == null || signInTask.IsFaulted || signInTask.IsCanceled)
            signInTask = SignIn();
        return signInTask;
    }

    private static async Task SignIn()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            InitializationOptions options = new InitializationOptions();
            options.SetProfile("p" + Guid.NewGuid().ToString("N").Substring(0, 12));
            await UnityServices.InitializeAsync(options);
        }
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }
}
