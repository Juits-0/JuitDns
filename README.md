# JuitDns

Türkiye'deki DNS ve DPI engellerini (Discord vb.) aşmak için tek tıklık Windows aracı.
Kaspersky gibi HTTPS tarayan antivirüslerle birlikte çalışacak şekilde yapıldı.

## Ne yapar?
- **DNS:** Windows'un yerleşik şifreli DNS'ini (DoH) Cloudflare ile açar (1.1.1.1 / 1.0.0.1). Operatör sahte "engel" adresi veremez.
- **DPI:** [GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI)'ı DNS yönlendirmesi olmadan başlatır (`-5 --set-ttl 5`).
- **Kaspersky tespiti:** Kaspersky HTTPS'i tarıyorsa hangi adresleri hariç tutman gerektiğini söyler.
- **Geri alma:** "Kapat" eski DNS ayarına döner (yedek: `%ProgramData%\JuitDns\yedek.json`).

## İki sürüm
- **`juitdns.exe`** — Türkiye için. DNS: Cloudflare.
- **`juitdns_yurt.exe`** — Cloudflare'in engellendiği ağlar için (yurt, okul, iş yeri). Sırayla Cloudflare → Quad9 → AdGuard → Google dener, engelli olanı atlar. Test ayrıca Discord ses sunucusunu da dener. Hiçbiri açık değilse [Cloudflare WARP](https://one.one.one.one) önerir.

İkisi aynı yedeği kullanır; hangisiyle açtıysan onunla kapat.

Ağın neyi engellediğini görmek için (ayar değiştirmez):
```
irm https://raw.githubusercontent.com/Juits-0/JuitDns/main/discord_teshis.ps1 | iex
```

## Kullanım
1. [Releases](../../releases) sayfasından `JuitDns.zip`'i indir, bir klasöre çıkar.
2. `juitdns.exe`'yi aç (yönetici izni ister).
3. **1) Aç** → bitti. **3) Test** Discord'a erişimi dener. **2) Kapat** her şeyi geri alır.

Komut satırı: `juitdns.exe ac | kapat | test`

Bilgisayar yeniden başlayınca DNS ayarı kalır, GoodbyeDPI kapanır; açılışta bir kez "Aç" yeterli.

### Kaspersky kullananlar
Kaspersky → Ayarlar → Ağ ayarları → Şifreli bağlantıları tarama → Hariç tutulanlar'a ekle:
`discord.com`, `discord.gg`, `discordapp.com`, `discordapp.net`, `discord.media`

## Derleme
Ek kurulum gerekmez, Windows'taki .NET Framework derleyicisi yeter:
```
derle.cmd
```
Çıktı `juitdns.exe`; yanına GoodbyeDPI'ın `x86_64\` klasörünü (goodbyedpi.exe, WinDivert.dll, WinDivert64.sys) koy.

## Lisans
JuitDns kodu MIT. Pakete eklenen GoodbyeDPI (Apache 2.0) ve WinDivert (LGPL v3) kendi lisanslarıyla dağıtılır; metinleri `licenses\` klasöründe.
