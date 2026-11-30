SONDAGGI LIVE - versione Socket TCP
Aprire SondaggiLive.sln in Visual Studio 2022 con .NET 8 e sviluppo desktop .NET.
Avviare prima SondaggiServer, poi due o piu istanze di SondaggiClient.
Server e client usano 127.0.0.1:5000 (stesso PC).
Protocollo ASCII: VOTE|0$, OK|0$, RESULTS|1|0|0$, ERROR|messaggio$, GET$.
Un voto modificabile per connessione. I voti restano in memoria anche dopo la disconnessione, fino al riavvio del server.
Per riconnettersi, riaprire il client. Nessun database o account.
Il server usa Accept e un Thread per client; lock protegge i conteggi e gli invii.
Il client usa Connect, Send e Receive; BeginInvoke aggiorna Windows Forms.
Test: votare Pizza, cambiare in Sushi (totale invariato), votare da un secondo client, chiudere il server.
Non compilato o eseguito in Visual Studio in questo ambiente.
