using System.Net;
using System.Net.Sockets;
using System.Text;

namespace SondaggiClient;
public class MainForm : Form
{
    readonly Color dark = Color.FromArgb(17, 27, 33);
    readonly Color panel = Color.FromArgb(32, 44, 51);
    readonly Color green = Color.FromArgb(0, 168, 132);
    readonly Color bg = Color.FromArgb(11, 20, 26);
    readonly string[] choices = { "Pizza", "Hamburger", "Sushi" };
    readonly Button[] voteButtons = new Button[3];
    readonly Label[] resultLabels = new Label[3];
    readonly ProgressBar[] bars = new ProgressBar[3];
    readonly Label status = new();
    readonly Label total = new();
    Socket? client;
    readonly Label dot = new();
    bool connected;

    public MainForm()
    {
        Text = "Sondaggi Live";
        Size = new Size(980, 690);
        MinimumSize = new Size(850, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = bg;
        Font = new Font("Segoe UI", 10);
        BuildUI();
        Shown += async (_, _) => await Connect();
        FormClosing += (_, _) => client?.Close();
    }

    void BuildUI()
    {
        TableLayoutPanel struttura = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        struttura.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
        struttura.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(struttura);

        Panel sidebar = new() { Dock = DockStyle.Fill, BackColor = dark };
        struttura.Controls.Add(sidebar, 0, 0);
        sidebar.Controls.Add(new Label { Text = "◉  Sondaggi", ForeColor = Color.White, Font = new Font("Segoe UI", 19, FontStyle.Bold), Location = new Point(22, 25), AutoSize = true });
        sidebar.Controls.Add(new Label { Text = "SONDAGGI", ForeColor = Color.FromArgb(134, 150, 160), Location = new Point(24, 100), AutoSize = true });
        Panel room = new() { BackColor = panel, Location = new Point(8, 137), Size = new Size(234, 78) };
        sidebar.Controls.Add(room);
        room.Controls.Add(new Label { Text = "●", ForeColor = green, Font = new Font("Segoe UI", 22), Location = new Point(12, 16), AutoSize = true });
        room.Controls.Add(new Label { Text = "Sondaggio generale", ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Location = new Point(51, 13), AutoSize = true });
        room.Controls.Add(new Label { Text = "Vota e guarda i risultati", ForeColor = Color.Silver, Font = new Font("Segoe UI", 8), Location = new Point(51, 42), AutoSize = true });
        sidebar.Controls.Add(new Label { Text = "Progetto didattico TCP multiclient", ForeColor = Color.Gray, Font = new Font("Segoe UI", 8), Location = new Point(18, 600), AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Bottom });

        TableLayoutPanel principale = new()
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        principale.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        principale.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        struttura.Controls.Add(principale, 1, 0);

        Panel header = new() { Dock = DockStyle.Fill, BackColor = panel, Margin = Padding.Empty };
        principale.Controls.Add(header, 0, 0);
        dot.Text = "●";
        dot.ForeColor = Color.Orange;
        dot.Font = new Font("Segoe UI", 24);
        dot.Location = new Point(20, 16);
        dot.AutoSize = true;
        header.Controls.Add(dot);
        header.Controls.Add(new Label { Text = "Sondaggio generale", ForeColor = Color.White, Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(65, 12), AutoSize = true });
        status.Text = "Connessione in corso...";
        status.ForeColor = Color.LightGray;
        status.Location = new Point(67, 45);
        status.AutoSize = true;
        header.Controls.Add(status);

        Panel content = new() { Dock = DockStyle.Fill, BackColor = bg, AutoScroll = true, Margin = Padding.Empty };
        principale.Controls.Add(content, 0, 1);

        Panel card = new() { Size = new Size(540, 455), BackColor = panel };
        content.Controls.Add(card);
        Label nota = new()
        {
            Text = "I risultati si aggiornano automaticamente per tutti i client.",
            ForeColor = Color.FromArgb(134, 150, 160),
            AutoSize = true
        };
        content.Controls.Add(nota);

        void CentraContenuto()
        {
            int larghezza = content.ClientSize.Width;
            int sinistra = Math.Max(16, (larghezza - card.Width) / 2);
            card.Location = new Point(sinistra, 36);
            nota.Location = new Point(sinistra, card.Bottom + 20);
        }
        content.Resize += (_, _) => CentraContenuto();
        CentraContenuto();

        card.Controls.Add(new Label { Text = "SONDAGGIO LIVE", ForeColor = green, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(25, 22), AutoSize = true });
        card.Controls.Add(new Label { Text = "Qual è il tuo cibo preferito?", ForeColor = Color.White, Font = new Font("Segoe UI", 17, FontStyle.Bold), Location = new Point(25, 50), AutoSize = true });
        card.Controls.Add(new Label { Text = "Un solo voto per connessione. Puoi cambiarlo.", ForeColor = Color.LightGray, Location = new Point(26, 93), AutoSize = true });

        for (int i = 0; i < 3; i++)
        {
            int index = i;
            int y = 137 + i * 87;
            voteButtons[i] = new Button { Text = choices[i], Location = new Point(25, y), Size = new Size(160, 37), FlatStyle = FlatStyle.Flat, BackColor = green, ForeColor = Color.White, Cursor = Cursors.Hand, Enabled = false };
            voteButtons[i].FlatAppearance.BorderSize = 0;
            voteButtons[i].Click += (_, _) => Vote(index);
            card.Controls.Add(voteButtons[i]);
            resultLabels[i] = new Label { Text = "0 voti (0%)", ForeColor = Color.White, Location = new Point(207, y + 8), AutoSize = true };
            card.Controls.Add(resultLabels[i]);
            bars[i] = new ProgressBar { Location = new Point(25, y + 45), Size = new Size(470, 10), Maximum = 100, Style = ProgressBarStyle.Continuous };
            card.Controls.Add(bars[i]);
        }
        total.Text = "Totale voti: 0";
        total.ForeColor = Color.LightGray;
        total.Location = new Point(25, 417);
        total.AutoSize = true;
        card.Controls.Add(total);
    }

    //---------------------------------CODICE----------------------------------------------

    async Task Connect()
    {
        try
        {
            IPAddress ipAddress = IPAddress.Parse("127.0.0.1"); // indirizzo del server
            IPEndPoint remoteEndPoint = new IPEndPoint(ipAddress, 5000); // indirizzo e porta del server
            Socket socket = new Socket(ipAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp); // crea la socket TCP
            client = socket;
            await Task.Run(() => socket.Connect(remoteEndPoint)); // connette senza bloccare la finestra
            if (IsDisposed || Disposing) { socket.Close(); return; }
            connected = true;
            status.Text = "Server connesso";
            status.ForeColor = green;
            dot.ForeColor = green;
            foreach (Button button in voteButtons) button.Enabled = true;
            Thread thread = new Thread(() => Listen(socket)); // crea un thread per ricevere i messaggi
            thread.IsBackground = true;
            thread.Start(); // avvia la ricezione
        }
        catch (Exception)
        {
            if (!IsDisposed && !Disposing) Disconnesso();
        }
    }

    void Vote(int index)
    {
        if (!connected || client == null) return; // impedisce il voto se il server non è connesso
        try
        {
            byte[] msg = Encoding.ASCII.GetBytes($"VOTE|{index}$"); // converte il voto in byte con terminatore
            int sent = 0;
            while (sent < msg.Length) // invia tutti i byte anche in caso di invio parziale
            {
                int n = client.Send(msg, sent, msg.Length - sent, SocketFlags.None);
                if (n == 0) throw new SocketException((int)SocketError.ConnectionReset);
                sent += n;
            }
        }
        catch (SocketException) { Disconnesso(); }
        catch (ObjectDisposedException) { Disconnesso(); }
    }

    void Listen(Socket socket)
    {
        byte[] bytes = new byte[1024]; // buffer di ricezione
        string data = ""; // accumula i dati ricevuti
        try
        {
            while (true)
            {
                int bytesRec = socket.Receive(bytes); // riceve i byte dal server
                if (bytesRec == 0) break; // rileva la chiusura della connessione
                data += Encoding.ASCII.GetString(bytes, 0, bytesRec); // converte i byte in testo
                int end;
                while ((end = data.IndexOf('$')) != -1) // cerca il terminatore del messaggio
                {
                    string message = data[..end]; // estrae un messaggio completo
                    data = data[(end + 1)..]; // conserva eventuali dati successivi
                    if (IsDisposed || Disposing) return;
                    BeginInvoke((Action)(() => HandleMessage(message))); // aggiorna la grafica sul thread della finestra
                }
            }
        }
        catch (SocketException) { /* connessione interrotta */ }
        catch (ObjectDisposedException) { /* socket chiusa */ }
        catch (InvalidOperationException) { /* finestra chiusa */ }
        finally
        {
            if (!IsDisposed && !Disposing)
            {
                try { BeginInvoke((Action)Disconnesso); }
                catch (InvalidOperationException) { /* finestra chiusa */ }
            }
        }
    }

    void Disconnesso()
    {
        connected = false; // aggiorna lo stato della connessione
        client?.Close(); // chiude la socket
        status.Text = "Server disconnesso";
        status.ForeColor = Color.OrangeRed;
        dot.ForeColor = Color.OrangeRed;
        foreach (Button button in voteButtons) button.Enabled = false;
    }

    void HandleMessage(string message)
    {
        string[] parts = message.Split('|'); // separa comando e parametri
        if (parts[0] == "OK") // conferma del voto
        {
            if (parts.Length != 2 || !int.TryParse(parts[1], out int selected)) return;
            for (int i = 0; i < voteButtons.Length; i++)
            {
                voteButtons[i].Text = i == selected ? "✓ " + choices[i] : choices[i];
                voteButtons[i].BackColor = i == selected ? green : Color.FromArgb(55, 70, 78);
            }
        }
        else if (parts[0] == "ERROR") // errore segnalato dal server
        {
            MessageBox.Show(parts.Length > 1 ? parts[1] : "Errore");
        }
        else if (parts[0] == "RESULTS" && parts.Length == 4 &&
                 int.TryParse(parts[1], out int a) && int.TryParse(parts[2], out int b) && int.TryParse(parts[3], out int c))
        {
            int[] counts = { a, b, c }; // conteggi ricevuti dal server
            int sum = a + b + c; // totale dei voti
            total.Text = $"Totale voti: {sum}";
            for (int i = 0; i < 3; i++)
            {
                int percent = sum == 0 ? 0 : (int)Math.Round(counts[i] * 100.0 / sum); // calcola la percentuale
                resultLabels[i].Text = $"{counts[i]} voti ({percent}%)";
                bars[i].Value = Math.Clamp(percent, 0, 100);
            }
        }
    }
}
