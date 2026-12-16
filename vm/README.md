# Kustbageriet – Produktionsportal

En intern webbportal där bageripersonalen kan se och ladda ner
en sammanställning av förbeställningar för valt upphämtningsdatum.

Portalen körs på en Linux-VM med Nginx som webbserver och
reverse proxy mot en Azure Function som hämtar data från Azure SQL.

## Installation

Förutsätter att Azure Function och Azure SQL är driftsatta.

Kör de lokala kommandona i **Git Bash på Windows**. Efter inloggning
via SSH kör du installationskommandona i **Bash på Ubuntu-servern**.

**Endast första gången** – skapa nyckelparet om det saknas.
Om du redan har `~/.ssh/kustbageriet-dev` och `~/.ssh/kustbageriet-dev.pub`
går du direkt till nästa steg.

```bash
mkdir -p ~/.ssh
ssh-keygen -t ed25519 -C "kustbageriet-dev" -f ~/.ssh/kustbageriet-dev
```

**Varje gång du skapar en VM** – kopiera den publika nyckeln till
Windows urklipp. Nyckelparet finns kvar på din dator när VM:n raderas.

```bash
clip.exe < ~/.ssh/kustbageriet-dev.pub
```

Skapa en VM med Ubuntu Server 24.04 LTS i den tilldelade resursgruppen
i Sweden Central. Välj minsta tillgängliga B-storlek och en publik IP.
Ange `azureuser`, välj **Use existing public key** och klistra in
den publika SSH-nyckeln.

Begränsa inkommande SSH-trafik (TCP 22) i nätverkskortets NSG till
administratörens publika IPv4-adress (`/32`). Kontrollera att ingen
SSH-regel tillåter `Any` som källa.

Detta begränsar åtkomsten till servern och minskar angreppsytan.
Port 80 och 443 behöver inte öppnas mot internet eftersom åtkomst
till webbservern sker via en SSH-tunnel.

Kör följande i Git Bash från projektets rot. Ersätt `<VM_PUBLIC_IP>`
med VM:ens publika IP-adress för att överföra filerna och ansluta via SSH.

```bash
VM_IP="<VM_PUBLIC_IP>"

scp -i ~/.ssh/kustbageriet-dev \
  vm/index.html vm/nginx/kustbageriet.conf \
  vm/nginx/kustbageriet-key.conf.example vm/ssh/00-kustbageriet.conf \
  "azureuser@$VM_IP:~/"

ssh -i ~/.ssh/kustbageriet-dev "azureuser@$VM_IP"
```

Installera Nginx i SSH-sessionen på VM:n. Vänta tills installationen
är klar och terminalprompten visas igen.

```bash
sudo apt update
sudo apt install nginx -y
```

Kopiera sedan webbplatsen och konfigurationsfilerna från användarens
hemkatalog till respektive katalog på VM:n.

```bash
sudo mkdir -p /var/www/kustbageriet
sudo cp ~/index.html /var/www/kustbageriet/
sudo cp ~/kustbageriet.conf /etc/nginx/sites-available/kustbageriet
sudo cp ~/00-kustbageriet.conf /etc/ssh/sshd_config.d/
```

Öppna Nginx-konfigurationen och jämför raden `proxy_pass` med
`Invoke url` från publiceringen av `GenerateProductionReport`.

```bash
sudo nano /etc/nginx/sites-available/kustbageriet
```

Ändra bara värdnamnet om det har ändrats. Om funktionen har adressen
`https://min-app.azurewebsites.net/api/production-report` ska raden se ut så här.

```nginx
proxy_pass https://min-app.azurewebsites.net;
```

Nginx vidarebefordrar sökvägen automatiskt. Behåll semikolonet
direkt efter värdnamnet.

Hämta funktionsnyckeln `default` i Azure Portal under
**Function App → Functions → GenerateProductionReport → Function Keys**.
Skapa en skyddad fil från mallen och ersätt endast `YOUR_FUNCTION_KEY`
med nyckeln. Behåll citattecknen och semikolonet.

```bash
sudo install -m 600 ~/kustbageriet-key.conf.example \
  /etc/nginx/snippets/kustbageriet-key.conf

sudo nano /etc/nginx/snippets/kustbageriet-key.conf
```

Aktivera konfigurationen på en ny installation.

```bash
sudo unlink /etc/nginx/sites-enabled/default

sudo ln -s /etc/nginx/sites-available/kustbageriet \
  /etc/nginx/sites-enabled/kustbageriet

sudo sshd -t && sudo systemctl reload ssh
sudo nginx -t && sudo systemctl restart nginx
```

Kontrollera att Nginx endast lyssnar på `127.0.0.1:80` och att
webbplatsen svarar med `200 OK`.

```bash
sudo ss -tlnp | grep nginx
curl -I http://127.0.0.1
```

## Åtkomst

Behåll SSH-sessionen öppen. Starta tunneln i ett nytt Git Bash-fönster
på din dator och ange VM:ens publika IP-adress igen.

```bash
VM_IP="<VM_PUBLIC_IP>"

ssh -i ~/.ssh/kustbageriet-dev \
  -L 127.0.0.1:8080:127.0.0.1:80 \
  -N "azureuser@$VM_IP"
```

Låt tunneln vara öppen och besök http://127.0.0.1:8080 i webbläsaren.
Välj ett datum med beställningar, klicka på **Visa rapport** och
jämför tabellen med den nedladdade CSV-filen.

## Säkerhet

- SSH från internet är begränsad till administratörens publika IP-adress.
- Lösenordsautentisering och direkt root-inloggning via SSH är avstängda.
- Nginx lyssnar endast på localhost.
- Function Key lagras på VM:n med filbehörighet `600` och ska aldrig sparas i Git.
- Kommunikation med Azure Function sker via HTTPS med certifikatverifiering.

## Begränsningar

Åtkomst sker genom en SSH-tunnel för att undvika att exponera
webbservern mot internet. Lösningen är avsedd för demonstration.

I en produktionsmiljö skulle personalen behöva en mer
användarvänlig åtkomstlösning, exempelvis HTTPS med
Microsoft Entra ID eller åtkomst via VPN.
