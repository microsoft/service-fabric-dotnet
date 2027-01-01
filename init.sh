#!/bin/bash

add-apt-repository -y ppa:dotnet/backports

# Ubuntu's own gh package is too old for the options used by skills
keyring=/etc/apt/keyrings/githubcli-archive-keyring.gpg
wget -qO $keyring https://cli.github.com/packages/githubcli-archive-keyring.gpg
echo "deb [arch=$(dpkg --print-architecture) signed-by=$keyring] https://cli.github.com/packages stable main" \
  > /etc/apt/sources.list.d/github-cli.list

# Ubuntu doesn't have a powershell package
source /etc/os-release
wget -qO /tmp/packages-microsoft-prod.deb "https://packages.microsoft.com/config/ubuntu/$VERSION_ID/packages-microsoft-prod.deb"
dpkg -i /tmp/packages-microsoft-prod.deb
rm /tmp/packages-microsoft-prod.deb

apt-get update

apt-get install -y aspnetcore-runtime-8.0
apt-get install -y aspnetcore-runtime-9.0
apt-get install -y aspnetcore-runtime-10.0
apt-get install -y dotnet-sdk-11.0

apt-get install -y gh
apt-get install -y powershell
