using P2PMessenger.Core.Models;

namespace P2PMessenger.Managers;

public class ConnectionManager : IConnectionManager
{
    private readonly List<PeerInfo> _knownPeers;
    private readonly object _syncLock = new();

    public ConnectionManager()
    {
        _knownPeers = new List<PeerInfo>();
    }

    public void AddPeer(PeerInfo newPeer)
    {
        lock (_syncLock)
        {
            if (!_knownPeers.Any(existing => existing.EndPoint.Equals(newPeer.EndPoint)))
            {
                _knownPeers.Add(newPeer);
            }
        }
    }

    public void RemovePeer(PeerInfo targetPeer)
    {
        lock (_syncLock)
        {
            _knownPeers.RemoveAll(p => p.EndPoint.Equals(targetPeer.EndPoint));
        }
    }

    public List<PeerInfo> GetActivePeers()
    {
        lock (_syncLock)
        {
            foreach (PeerInfo peer in _knownPeers)
            {
                peer.Status = peer.IsExpired() ? "Offline" : "Online";
            }

            return new List<PeerInfo>(_knownPeers);
        }
    }

    public bool IsPeerConnected(PeerInfo checkPeer)
    {
        lock (_syncLock)
        {
            PeerInfo? foundPeer = _knownPeers.FirstOrDefault(p => p.EndPoint.Equals(checkPeer.EndPoint));
            return foundPeer != null && !foundPeer.IsExpired();
        }
    }
}
