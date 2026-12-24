# Fixes of joining
On Merged of 24-12, 12:57. The reasons are in REPORT.md. Nothing in a prefab or a scene changes. The words of `Different` must stay exactly as they are: a 0.5.0 compares them letter by letter.

## 1. Both addresses, each with what it is for
`Assets/Scripts/Net/Session.cs`

OLD
```
using System.Net;
using System.Net.Sockets;
```
NEW
```
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
```

OLD
```
    const string NoCloud = "Codes do not work yet: this game is not linked to Unity Cloud. An address does.";
```
NEW
```
    const string NoCloud = "That is not an address. Type the numbers your friend sees, such as 192.168.0.12.";
```

OLD
```
    public string Invitation { get; private set; } = "";

```
NEW
```
    public string Invitation { get; private set; } = "";
    // The address on this network, and the one of Tailscale. Empty when there is none. A code has neither.
    public string Near { get; private set; } = "";
    public string Far { get; private set; } = "";

```

OLD
```
            Invitation = Address();
```
NEW
```
            (Near, Far) = (OnThisNetwork(), OnTailscale());
            Invitation = string.Join(" or ", new[] { Near, Far }.Where(a => a != ""));
```

OLD
```
            if (!Manager.StartHost()) Problem = $"Port {Port} is taken. Is the game already hosting on this computer?";
```
NEW
```
            if (!Manager.StartHost()) Problem = $"Something else on this computer uses port {Port}. Is the game open twice? Close one.";
```

OLD
```
        else if (!IPAddress.TryParse(wanted, out _)) Fail($"{wanted} is not an address. It looks like 192.168.0.12.");
```
NEW
```
        // Windows takes 192.168.1 for an address too.
        else if (wanted.Split('.').Length != 4 || !IPAddress.TryParse(wanted, out _)) Fail($"{wanted} is not an address. It looks like 192.168.0.12.");
```

OLD
```
        (IsBusy, isLeaving, Problem, Invitation) = (true, false, "", "");
```
NEW
```
        (IsBusy, isLeaving, Problem, Invitation, Near, Far) = (true, false, "", "", "", "");
```

OLD
```
        if (!isLeaving && !wasHost && !isOver) Problem = reason == Full || reason == Different ? reason : IsOn ? HostGone : $"Nobody opens at {wanted}.";
```
NEW
```
        if (!isLeaving && !wasHost && !isOver) Problem = reason == Full ? reason : reason == Different ? $"{reason}\nYou have {Application.version}. Everybody needs the newest one." : IsOn ? HostGone : NotIn();
```

OLD
```
    // The address of Tailscale when it is on, because that also works from another house. Otherwise the one of this network.
    static string Address()
    {
        string far = Towards("100.100.100.100");
        string[] parts = far.Split('.');
        // Tailscale gives everybody an address from 100.64 up to 100.127.
        bool isTailscale = parts[0] == "100" && int.Parse(parts[1]) is >= 64 and < 128;
        return isTailscale ? far : Towards("8.8.8.8");
    }
```
NEW
```
    // Why this computer did not get in, and what to do.
    string NotIn()
    {
        // Another build can be so different that it hangs up without a word.
        if (Manager.DisconnectEvent == NetworkTransport.DisconnectEvents.ClosedByRemote) return $"Your friend's game hung up at once. Do you both have version {Application.version}?";
        string nobody = $"Nobody opens at {wanted}. Your friend first chooses OPEN, and Allow when Windows asks.\n";
        if (!IsTailscale(wanted)) return nobody + "This address only works on the same Wi-Fi. From another house, use Tailscale.";
        return nobody + (OnTailscale() == "" ? "This is an address of Tailscale, and Tailscale is not on here. On the same Wi-Fi, use the other address." : "Is Tailscale on at your friend's too, and did they share their computer with you?");
    }

    // Tailscale gives everybody an address from 100.64 up to 100.127.
    static bool IsTailscale(string address)
    {
        string[] parts = address.Split('.');
        return parts[0] == "100" && int.Parse(parts[1]) is >= 64 and < 128;
    }

    static string OnTailscale()
    {
        string own = Towards("100.100.100.100");
        return IsTailscale(own) ? own : "";
    }

    // Only a real adapter with a router behind it: not one of a VPN or of a virtual computer.
    static string OnThisNetwork()
    {
        string[] own = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211)
            .Select(n => n.GetIPProperties()).Where(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
            .SelectMany(p => p.UnicastAddresses).Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork).Select(a => a.Address.ToString()).ToArray();
        string used = Towards("8.8.8.8");
        return own.Contains(used) ? used : own.FirstOrDefault() ?? "";
    }
```

## 2. The sheet at the gate says what to do
`Assets/Scripts/Net/Lobby.cs`

OLD
```
        else Say("Opening with a code needs Unity Cloud, and this game is not linked to it yet.\nOn the same network, or with Tailscale, an address is enough.", 17, 98f, Paper.Faded);
```
NEW
```
        else Say("You get an address to give to your friends.\nNot in the same house? Then everybody first turns on Tailscale.", 17, 98f, Paper.Faded);
```

OLD
```
        if (Session.Now != null) Say(Session.Now.Problem, 20, -140f, Paper.Red);
```
NEW
```
        if (Session.Now != null) Paper.Write(sheet, Session.Now.Problem, 17, new Vector2(0f, -145f), new Vector2(Size.x - 60f, 110f), TextAnchor.MiddleCenter, Paper.Red);
```

OLD
```
        Say("Somebody is walking to the gate...", 24, 40f, Paper.Ink);
```
NEW
```
        Say("Somebody is walking to the gate...", 24, 40f, Paper.Ink);
        Say("This can take 20 seconds.", 17, 5f, Paper.Faded);
```

OLD
```
            Say(Session.Now.Invitation, 36, 172f, Paper.Red);
```
NEW
```
            WriteAddress(Session.Now);
```

OLD
```
        if (count > 1) Say(Talk.Now.Problem == "" ? Talk.Hint : Talk.Now.Problem, 17, -170f, Talk.Now.Problem == "" ? Paper.Faded : Paper.Red);
```
NEW
```
        if (count > 1) Say(Talk.Now.Problem == "" ? Talk.Hint : Talk.Now.Problem, 17, -170f, Talk.Now.Problem == "" ? Paper.Faded : Paper.Red);
        else Say("Windows may ask about the network: choose Allow, or nobody can come in.\nThe question can be behind the game: Alt+Tab.", 17, -174f, Paper.Ink);
```

OLD
```
    // The night of the host is the one that counts.
```
NEW
```
    void WriteAddress(Session session)
    {
        if (session.Invitation == "") Say("No network. Connect this computer, then LEAVE and open again.", 20, 172f, Paper.Red);
        else if (session.Near == "" || session.Far == "") Say(session.Invitation, 36, 172f, Paper.Red);
        else
        {
            Say($"{session.Near}  on the same Wi-Fi", 24, 184f, Paper.Red);
            Say($"{session.Far}  from another house, with Tailscale", 24, 156f, Paper.Red);
        }
    }

    // The night of the host is the one that counts.
```
