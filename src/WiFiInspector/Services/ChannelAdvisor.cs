using WiFiInspector.Models;

namespace WiFiInspector.Services;

/// <summary>Suggests the least-congested channel by weighting overlapping neighbours by signal strength.</summary>
public static class ChannelAdvisor
{
    public static (int channel, string reason) Best24(IEnumerable<NetworkItem> networks)
    {
        var list = networks.Where(n => n.Band == "2,4 GHz").ToList();
        if (list.Count == 0) return (1, "sem vizinhos detectados");
        var scores = new[] { 1, 6, 11 }.Select(ch => (ch, score: list.Sum(n => Interference(ch, n)))).OrderBy(x => x.score).ToList();
        var best = scores[0];
        int same = list.Count(n => n.Channel == best.ch);
        return (best.ch, same == 0 ? "nenhuma rede no mesmo canal" : $"{same} rede(s) no canal, menor interferência");
    }

    public static (int channel, string reason) Best5(IEnumerable<NetworkItem> networks)
    {
        int[] candidates = [36, 40, 44, 48, 149, 153, 157, 161];
        var list = networks.Where(n => n.Band == "5 GHz").ToList();
        var best = candidates.Select(ch => (ch, score: list.Where(n => Math.Abs(n.Channel - ch) < 4 + n.Width / 10).Sum(n => Weight(n.Rssi))))
            .OrderBy(x => x.score).First();
        return (best.ch, best.score == 0 ? "canal livre (sem DFS)" : "menor ocupação entre canais sem DFS");
    }

    private static double Interference(int channel, NetworkItem n)
    {
        int distance = Math.Abs(n.Channel - channel);
        if (distance >= 5) return 0;
        return Weight(n.Rssi) * (1 - distance / 5.0);
    }

    private static double Weight(int rssi) => Math.Pow(10, (rssi + 100) / 20.0);
}
