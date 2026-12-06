using FishNet.Broadcast;

public struct LobbySelection : IBroadcast
{
    public int Level;
    public bool Dedicated;
}
