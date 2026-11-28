# JuitDns - Discord ses teşhisi (hiçbir ayarı değiştirmez, yalnız test eder)
$ErrorActionPreference = 'SilentlyContinue'
function Doh($h) { try { ((Invoke-RestMethod -TimeoutSec 8 -Headers @{accept='application/dns-json'} "https://1.1.1.1/dns-query?name=$h&type=A").Answer | ? type -eq 1 | select -Expand data) -join ',' } catch { 'DoH HATA' } }
function Sys($h) { try { (Resolve-DnsName $h -Type A -DnsOnly -ErrorAction Stop | ? IPAddress | select -Expand IPAddress) -join ',' } catch { 'COZULEMEDI' } }
function Tcp($ip, $port) { $c = New-Object Net.Sockets.TcpClient; try { $ok = $c.BeginConnect($ip, $port, $null, $null).AsyncWaitHandle.WaitOne(5000); if ($ok -and $c.Connected) { 'ACIK' } else { 'KAPALI' } } finally { $c.Close() } }
function Https($u) { $o = & curl.exe -s -o NUL -w "%{http_code}" --max-time 10 $u 2>&1; if ($o -eq '000') { "BASARISIZ (curl $LASTEXITCODE)" } else { "HTTP $o" } }

"== 1) DNS (sistem / Cloudflare DoH) =="
foreach ($h in 'discord.com', 'discord.media', 'latency.discord.media', 'gateway.discord.gg') { "{0,-24} sistem: {1}  |  doh: {2}" -f $h, (Sys $h), (Doh $h) }

"== 2) HTTPS =="
foreach ($u in 'https://discord.com/api/v9/gateway', 'https://latency.discord.media/rtc') { "{0,-40} {1}" -f $u, (Https $u) }

"== 3) Ses sunucusu IP'lerine TCP 443 (IP engeli var mi) =="
$ips = @()
try { $ips = (& curl.exe -s --max-time 10 https://latency.discord.media/rtc | ConvertFrom-Json) | select -First 4 } catch {}
if (-not $ips) { "Sunucu listesi alinamadi" }
foreach ($r in $ips) { "{0,-12} {1,-16} {2}" -f $r.region, $r.ips[0], (Tcp $r.ips[0] 443) }

"== 4) Sifreli DNS saglayicilarina erisim =="
foreach ($d in @(@('Cloudflare 1.1.1.1', '1.1.1.1'), @('Google 8.8.8.8', '8.8.8.8'), @('Quad9 9.9.9.9', '9.9.9.9'), @('AdGuard 94.140.14.14', '94.140.14.14'))) { "{0,-22} TCP 443: {1}" -f $d[0], (Tcp $d[1] 443) }
"{0,-22} {1}" -f 'dns.google (DoH)', (Https 'https://dns.google/resolve?name=discord.com&type=A')

"== 5) WARP uc noktasi (VPN calisir mi) =="
"{0,-22} TCP 443: {1}" -f 'WARP 162.159.192.1', (Tcp '162.159.192.1' 443)
