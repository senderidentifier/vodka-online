#!/usr/bin/env bash
set -euo pipefail

if [[ "$(id -u)" -ne 0 ]]; then
  echo "Exécutez ce script avec sudo."
  exit 1
fi

if [[ -z "${OPENVPN_REMOTE:-}" ]]; then
  echo "Définissez OPENVPN_REMOTE avec le nom DNS ou l’adresse publique du serveur."
  exit 1
fi

repo_dir="${1:-}"
if [[ -z "$repo_dir" || ! -d "$repo_dir" ]]; then
  echo "Passez le chemin du dépôt en premier argument."
  exit 1
fi

apt-get update
apt-get install -y openvpn easy-rsa ufw

if ! command -v dotnet >/dev/null 2>&1; then
  curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
  bash /tmp/dotnet-install.sh --channel 8.0 --install-dir /usr/share/dotnet
  ln -sf /usr/share/dotnet/dotnet /usr/bin/dotnet
fi

mkdir -p /etc/openvpn/server/ccd
mkdir -p /etc/openvpn/server/easy-rsa
make-cadir /etc/openvpn/server/easy-rsa

cd /etc/openvpn/server/easy-rsa
./easyrsa init-pki
./easyrsa --batch build-ca nopass
./easyrsa --batch gen-req server nopass
./easyrsa --batch sign-req server server
./easyrsa --batch gen-dh
./easyrsa --batch gen-crl
openvpn --genkey secret pki/ta.key

cp "$repo_dir/scripts/openvpn-server.conf" /etc/openvpn/server/server.conf
chmod 600 /etc/openvpn/server/easy-rsa/pki/private/server.key

echo "net.ipv4.ip_forward=1" > /etc/sysctl.d/99-vodka-session.conf
sysctl -p /etc/sysctl.d/99-vodka-session.conf

ufw allow 1194/udp
ufw allow 8787/tcp

systemctl enable --now openvpn-server@server

mkdir -p /opt/vodka-session-relay
dotnet publish "$repo_dir/VodkaSessionRelay/VodkaSessionRelay.csproj" \
  -c Release \
  -r linux-x64 \
  --self-contained false \
  -o /opt/vodka-session-relay

cat > /etc/systemd/system/vodka-session-relay.service <<EOF
[Unit]
Description=Vodka Session Relay
After=network-online.target openvpn-server@server.service
Wants=network-online.target

[Service]
WorkingDirectory=/opt/vodka-session-relay
ExecStart=/usr/bin/dotnet /opt/vodka-session-relay/VodkaSessionRelay.dll
Environment=ASPNETCORE_URLS=http://0.0.0.0:8787
Environment=EASYRSA_PKI=/etc/openvpn/server/easy-rsa/pki
Environment=EASYRSA_BIN=/usr/share/easy-rsa/easyrsa
Environment=OPENVPN_CCD=/etc/openvpn/server/ccd
Environment=OPENVPN_REMOTE=$OPENVPN_REMOTE
Environment=OPENVPN_PORT=1194
Restart=always
User=root

[Install]
WantedBy=multi-user.target
EOF

systemctl daemon-reload
systemctl enable --now vodka-session-relay

echo "Serveur OpenVPN et relais installés."
echo "Exposez 1194/udp et 8787/tcp avec votre pare-feu."
