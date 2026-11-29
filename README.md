# JuitDns

Türkiye'deki DNS ve DPI engellerini (Discord vb.) aşmak için tek tıklık Windows aracı.
Kaspersky gibi HTTPS tarayan antivirüslerle birlikte çalışacak şekilde yapıldı.

## Hangi exe?
| Exe | Kimin için | Windows |
|---|---|---|
| **`juitdns.exe`** | Kaspersky **kullanmayanlar** | 10 ve 11 |
| **`kasperskyjuitdns.exe`** | Kaspersky kullananlar | 11 |
| **`juitdns_yurt.exe`** | Cloudflare'in engellendiği ağlar (yurt, okul, iş yeri) | 11 |

Üçü aynı yedeği kullanır; hangisiyle açtıysan onunla kapat.

## Ne yapar?
- **DNS:** Cloudflare'e (1.1.1.1 / 1.0.0.1) geçer; Windows 11'de şifreli DNS'i (DoH) de açar. Operatör sahte "engel" adresi veremez.
- **DPI:** Pakette gelen [GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI)'ı arka planda başlatır. `juitdns.exe` DNS yönlendirmesini de açar (Windows 10'da şart); Kaspersky sürümü bunu kapatır, çünkü Kaspersky yönlendirmeyi bozar.
- **Geri alma:** "Kapat" eski DNS ayarına döner (yedek: `%ProgramData%\JuitDns\yedek.json`).
- **Yurt sürümü:** Sırayla Cloudflare → Quad9 → AdGuard → Google dener, engelli olanı atlar. Hiçbiri açık değilse [Cloudflare WARP](https://one.one.one.one) önerir.

Ağın neyi engellediğini görmek için (ayar değiştirmez):
```
irm https://raw.githubusercontent.com/Juits-0/JuitDns/main/discord_teshis.ps1 | iex
```

## Kullanım
1. [Releases](../../releases) sayfasından `JuitDns.zip`'i indir, bir klasöre çıkar.
2. Yukarıdaki tablodan sana uyan exe'yi aç (yönetici izni ister).
3. **1) Aç** → bitti. **3) Test** Discord adreslerini tek tek dener; çalışmazsa bu ekranın fotoğrafı sorunu gösterir. **2) Kapat** her şeyi geri alır.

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
Çıktı `juitdns.exe`, `kasperskyjuitdns.exe` (`/define:KASPERSKY`) ve `juitdns_yurt.exe`; yanına GoodbyeDPI'ın `x86_64\` klasörünü (goodbyedpi.exe, WinDivert.dll, WinDivert64.sys) koy.

## Lisans
JuitDns kodu MIT. Pakete eklenen GoodbyeDPI (Apache 2.0) ve WinDivert (LGPL v3) kendi lisanslarıyla dağıtılır; metinleri `licenses\` klasöründe.
