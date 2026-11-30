using System.Net;
using System.Net.Sockets;
using System.Text;

IPAddress ipAddress = IPAddress.Parse("127.0.0.1"); // indirizzo del server locale
IPEndPoint localEndPoint = new IPEndPoint(ipAddress, 5000); // associa indirizzo e porta
Socket listener = new Socket(ipAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp); // crea la socket TCP
List<Socket> clients = new(); // contiene i client connessi
int[] votes = new int[3]; // contiene i voti delle tre risposte
string[] choices = { "Pizza", "Hamburger", "Sushi" }; // nomi delle risposte
object sync = new(); // protegge i dati condivisi tra thread

listener.Bind(localEndPoint); // associa la socket all'indirizzo e alla porta
listener.Listen(10); // mette il server in ascolto con coda di connessioni pendenti
Console.WriteLine("Server connesso - in ascolto sulla porta 5000");

while (true)
{
    Socket handler = listener.Accept(); // accetta un nuovo client
    Thread thread = new Thread(() => GestisciClient(handler)); // crea un thread dedicato al client
    thread.IsBackground = true;
    thread.Start(); // avvia la gestione del client
}

void GestisciClient(Socket handler)
{
    byte[] bytes = new byte[1024]; // buffer di ricezione del singolo client
    string data = ""; // accumula i dati ricevuti
    int previousVote = -1; // indica che il client non ha ancora votato
    string id = handler.RemoteEndPoint?.ToString() ?? "Client";
    try
    {
        lock (sync) // impedisce modifiche simultanee ai dati condivisi
        {
            clients.Add(handler);
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Client connesso: {id}");
            Invia(handler, Results()); // invia i risultati iniziali
        }
        while (true)
        {
            int bytesRec = handler.Receive(bytes); // riceve i byte dal client
            if (bytesRec == 0) break; // il client ha chiuso la connessione
            data += Encoding.ASCII.GetString(bytes, 0, bytesRec); // accumula il testo ricevuto
            int end;
            while ((end = data.IndexOf('$')) != -1) // cerca un messaggio completo
            {
                string message = data[..end]; // estrae il messaggio senza terminatore
                data = data[(end + 1)..]; // conserva eventuali dati successivi
                lock (sync)
                {
                    if (message == "GET") { Invia(handler, Results()); continue; }
                    if (!message.StartsWith("VOTE|") || !int.TryParse(message[5..], out int option) || option < 0 || option >= votes.Length)
                    {
                        Invia(handler, "ERROR|Voto non valido");
                        continue;
                    }
                    if (previousVote != option) // evita di contare due volte la stessa scelta
                    {
                        if (previousVote >= 0)
                        {
                            votes[previousVote]--; // rimuove il voto precedente
                            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {id}: voto cambiato da {choices[previousVote]} a {choices[option]}");
                        }
                        else Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {id}: voto per {choices[option]}");
                        votes[option]++; // aggiunge il nuovo voto
                        previousVote = option; // memorizza la scelta del client
                    }
                    else Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {id}: voto invariato per {choices[option]}");
                    Invia(handler, $"OK|{option}"); // conferma il voto
                    Broadcast(); // aggiorna tutti i client
                }
            }
        }
    }
    catch (SocketException) { /* connessione interrotta */ }
    catch (ObjectDisposedException) { /* socket chiusa */ }
    finally
    {
        lock (sync) clients.Remove(handler); // rimuove il client dalla lista
        handler.Close(); // libera la socket
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Client disconnesso: {id}");
    }
}

string Results() => $"RESULTS|{votes[0]}|{votes[1]}|{votes[2]}"; // costruisce il messaggio dei risultati

void Broadcast()
{
    foreach (Socket handler in clients.ToArray()) // scorre tutti i client connessi
    {
        try { Invia(handler, Results()); }
        catch (SocketException) { handler.Close(); }
        catch (ObjectDisposedException) { /* socket chiusa */ }
    }
}

void Invia(Socket handler, string message)
{
    byte[] msg = Encoding.ASCII.GetBytes(message + "$"); // converte il messaggio in byte e aggiunge il terminatore
    int sent = 0;
    while (sent < msg.Length) // continua finche tutti i byte sono stati inviati
    {
        int n = handler.Send(msg, sent, msg.Length - sent, SocketFlags.None);
        if (n == 0) throw new SocketException((int)SocketError.ConnectionReset);
        sent += n;
    }
}
