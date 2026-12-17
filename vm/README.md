# Kustbageriet – Produktionsportal

En intern webbportal där bageripersonalen kan se och ladda ner en sammanställning av förbeställningar för valt upphämtningsdatum.

Portalen körs på en Linux-VM med Nginx som webbserver och reverse proxy mot en Azure Function som hämtar data från Azure SQL.

## Installation

Förutsätter att Azure Function och Azure SQL är driftsatta samt att Azure CLI med Bicep är installerat.

Kör samtliga installationskommandon i **Git Bash på Windows** från projektets rot.

**Endast första gången** – skapa nyckelparet om det saknas. Om du redan har `~/.ssh/kustbageriet-dev` och `~/.ssh/kustbageriet-dev.pub` går du direkt till nästa steg.

```bash
mkdir -p ~/.ssh
ssh-keygen -t ed25519 -C "kustbageriet-dev" -f ~/.ssh/kustbageriet-dev
```

Skydda den privata nyckeln med en passphrase. Nyckelparet finns kvar på din dator när VM:n raderas.

**Inför varje ny terminalsession** – starta SSH Agent och lägg till den privata nyckeln om den inte redan är tillgänglig.

```bash
eval "$(ssh-agent -s)"
ssh-add ~/.ssh/kustbageriet-dev
```

Ange nyckelns passphrase när du blir tillfrågad. SSH Agent gör att deployment-skriptet kan ansluta via SSH och SCP utan att efterfråga passphrase vid varje anslutning.

Kör deployment-skriptet i samma Git Bash-session.

```bash
bash scripts/05-deploy-vm.sh
```

Skriptet provisionerar VM och nätverksresurser med Bicep, överför konfigurationsfilerna via SCP samt installerar och konfigurerar Nginx, produktionsportalen och SSH-hardening.

Inställningar för bland annat VM-storlek, region och SSH-nycklar finns i `scripts/variables.sh`.

Granska resultatet från Bicep What-if och godkänn deploymenten om endast avsedda resurser påverkas.

Hämta funktionsnyckeln `default` i Azure Portal under **Function App → Functions → GenerateProductionReport → Function Keys**.

Ange nyckeln när skriptet efterfrågar den. Inmatningen visas inte i terminalen och nyckeln sparas i en skyddad konfigurationsfil på VM:n.

Function App-hostname hämtas automatiskt och behöver inte anges manuellt.

När installationen är klar verifierar skriptet Nginx, HTTP-svar, SSH-konfiguration och lyssnande TCP-portar. Kontrollera att Nginx endast lyssnar på `127.0.0.1:80`.

Skriptet avbryts om VM:n redan finns. Befintliga resurser raderas inte automatiskt.

## Åtkomst

Efter avslutad deployment skriver skriptet ut kommandot för att öppna en SSH-tunnel.

Ersätt `<VM_PUBLIC_IP>` med VM:ens publika IP-adress om du behöver starta tunneln manuellt.

```bash
VM_IP="<VM_PUBLIC_IP>"

ssh -i ~/.ssh/kustbageriet-dev \
  -N -L 127.0.0.1:8080:127.0.0.1:80 \
  "azureuser@$VM_IP"
```

Låt tunneln vara öppen och besök http://127.0.0.1:8080 i webbläsaren.

Välj ett datum med beställningar, klicka på **Visa rapport** och jämför tabellen med den nedladdade CSV-filen.

Avsluta tunneln med `Ctrl+C`.

## Säkerhet

- SSH från internet är begränsad till administratörens publika IPv4-adress (`/32`).
- Lösenordsautentisering och direkt root-inloggning via SSH är avstängda.
- Nginx lyssnar endast på localhost.
- Port 80 och 443 öppnas inte för inkommande internettrafik.
- Function Key lagras på VM:n med filbehörighet `600` och ska aldrig sparas i Git.
- Kommunikation med Azure Function sker via HTTPS med certifikatverifiering.
- Den privata SSH-nyckeln sparas endast lokalt.

## Felsökning

Om SSH-anslutningen misslyckas med `Permission denied (publickey)`, kontrollera att den privata nyckeln är tillgänglig i SSH Agent.

```bash
ssh-add -l
```

Om Azure rapporterar `AllocationFailed` kan en annan tillgänglig VM-storlek väljas i `scripts/variables.sh`. Kontrollera om resurser har skapats innan deploymenten körs igen.

## Begränsningar

Deploymenten kräver manuellt godkännande av infrastrukturförändringar och inmatning av Function Key.

Åtkomst sker genom en SSH-tunnel för att undvika att exponera webbservern mot internet. Lösningen är avsedd för demonstration.

I en produktionsmiljö skulle personalen behöva en mer användarvänlig åtkomstlösning, exempelvis HTTPS med Microsoft Entra ID eller åtkomst via VPN.
