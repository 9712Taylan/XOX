using UnityEngine;
using FishNet;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using FishNet.Connection;
using FishNet.Transporting.Tugboat;

public class XOXGame : NetworkBehaviour
{
    private readonly SyncList<int> board = new SyncList<int>();
    private readonly SyncVar<int> turn = new SyncVar<int>(1);
    private readonly SyncVar<int> winner = new SyncVar<int>(0);

    private readonly SyncVar<int> xPlayer = new SyncVar<int>(-1);
    private readonly SyncVar<int> oPlayer = new SyncVar<int>(-1);

    private string ip = "localhost";
    private string message = "";

    public override void OnStartServer()
    {
        base.OnStartServer();
        ResetBoard();
    }

    private void ResetBoard()
    {
        board.Clear();

        for (int i = 0; i < 9; i++)
            board.Add(0);

        turn.Value = 1;
        winner.Value = 0;
    }

    [ServerRpc(RequireOwnership = false)]
    private void JoinGame(NetworkConnection sender = null)
    {
        if (sender.ClientId == xPlayer.Value ||
            sender.ClientId == oPlayer.Value)
            return;

        if (xPlayer.Value == -1)
            xPlayer.Value = sender.ClientId;
        else if (oPlayer.Value == -1)
            oPlayer.Value = sender.ClientId;
    }

    [ServerRpc(RequireOwnership = false)]
    private void MakeMove(int index, NetworkConnection sender = null)
    {
        int player = 0;

        if (sender.ClientId == xPlayer.Value)
            player = 1;
        else if (sender.ClientId == oPlayer.Value)
            player = 2;

        if (player == 0 ||
            player != turn.Value ||
            index < 0 || index >= 9 ||
            board[index] != 0 ||
            winner.Value != 0 ||
            oPlayer.Value == -1)
        {
            RejectMove(sender);
            return;
        }

        board[index] = player;

        CheckWinner();

        if (winner.Value == 0)
            turn.Value = player == 1 ? 2 : 1;
    }

    [TargetRpc]
    private void RejectMove(NetworkConnection target)
    {
        message = "Invalid move! Server rejected.";
    }

    private void CheckWinner()
    {
        int[,] lines = {
            {0,1,2}, {3,4,5}, {6,7,8},
            {0,3,6}, {1,4,7}, {2,5,8},
            {0,4,8}, {2,4,6}
        };

        for (int i = 0; i < 8; i++)
        {
            int a = lines[i, 0];
            int b = lines[i, 1];
            int c = lines[i, 2];

            if (board[a] != 0 &&
                board[a] == board[b] &&
                board[a] == board[c])
            {
                winner.Value = board[a];
                return;
            }
        }

        bool full = true;

        for (int i = 0; i < 9; i++)
            if (board[i] == 0)
                full = false;

        if (full)
            winner.Value = 3;
    }

    private void OnGUI()
    {
        var nm = InstanceFinder.NetworkManager;

        if (nm == null)
            return;

        GUILayout.BeginArea(new Rect(20, 20, 250, 600));

        GUILayout.Label("XOX MULTIPLAYER");
        GUILayout.Label("Server IP:");

        ip = GUILayout.TextField(ip);

        if (GUILayout.Button("Start Dedicated Server"))
            nm.ServerManager.StartConnection();

        if (GUILayout.Button("Start Host"))
        {
            nm.ServerManager.StartConnection();

            nm.GetComponent<Tugboat>()
                .SetClientAddress("localhost");

            nm.ClientManager.StartConnection();
        }

        if (GUILayout.Button("Connect Client"))
        {
            nm.GetComponent<Tugboat>()
                .SetClientAddress(ip);

            nm.ClientManager.StartConnection();
        }

        if (IsClientInitialized)
        {
            GUILayout.Label("Connected");

            if (GUILayout.Button("Join Game"))
                JoinGame();

            int id = nm.ClientManager.Connection.ClientId;

            string role = id == xPlayer.Value ? "X" :
                          id == oPlayer.Value ? "O" : "Spectator";

            GUILayout.Label("You are: " + role);

            GUILayout.Label("RTT: " +
                nm.TimeManager.RoundTripTime + " ms");

            if (GUILayout.Button("Cheat Test"))
                MakeMove(99);
        }

        if (IsServerInitialized)
        {
            if (GUILayout.Button("Server Reset"))
                ResetBoard();
        }

        GUILayout.Space(10);

        var simulator = nm.TransportManager.LatencySimulator;

        if (GUILayout.Button("Enable 150 ms Latency"))
        {
            simulator.SetLatency(150);
            simulator.SetEnabled(true);
        }

        if (GUILayout.Button("Disable Latency"))
        {
            simulator.SetLatency(0);
            simulator.SetEnabled(false);
        }

        GUILayout.Label("Simulated Latency: " +
            simulator.GetLatency() + " ms");

        GUILayout.Space(10);

        if (GUILayout.Button("Exit Game"))
        {
            Application.Quit();
        }

        GUILayout.Label(message);
        GUILayout.EndArea();

        if (!IsClientInitialized || board.Count != 9)
            return;

        float left = Screen.width / 2f - 150;
        float top = Screen.height / 2f - 150;

        GUIStyle turnStyle = new GUIStyle(GUI.skin.label);
        turnStyle.fontSize = 24;
        turnStyle.fontStyle = FontStyle.Bold;
        turnStyle.alignment = TextAnchor.MiddleCenter;

        GUI.Label(new Rect(left, top - 50, 300, 40),
            "Turn: " + (turn.Value == 1 ? "X" : "O"),
            turnStyle);

        GUIStyle cellStyle = new GUIStyle(GUI.skin.button);
        cellStyle.fontSize = 40;
        cellStyle.fontStyle = FontStyle.Bold;

        for (int i = 0; i < 9; i++)
        {
            string symbol = board[i] == 1 ? "X" :
                            board[i] == 2 ? "O" : "";

            Rect cell = new Rect(
                left + (i % 3) * 100,
                top + (i / 3) * 100,
                95, 95);

            if (board[i] == 1)
                GUI.contentColor = Color.cyan;
            else if (board[i] == 2)
                GUI.contentColor = Color.yellow;
            else
                GUI.contentColor = Color.white;

            if (GUI.Button(cell, symbol, cellStyle))
                MakeMove(i);

            GUI.contentColor = Color.white;
        }

        string result = "";

        if (winner.Value == 1) result = "X Wins!";
        if (winner.Value == 2) result = "O Wins!";
        if (winner.Value == 3) result = "Draw!";

        GUIStyle resultStyle = new GUIStyle(GUI.skin.label);
        resultStyle.fontSize = 28;
        resultStyle.fontStyle = FontStyle.Bold;
        resultStyle.alignment = TextAnchor.MiddleCenter;
        resultStyle.normal.textColor = Color.green;

        GUI.Label(new Rect(left, top + 310, 300, 50),
            result, resultStyle);
    }
}