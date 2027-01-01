#!/bin/bash

set -e

add-apt-repository -y ppa:dotnet/backports
apt-get update

apt-get install -y aspnetcore-runtime-8.0
apt-get install -y aspnetcore-runtime-9.0
apt-get install -y aspnetcore-runtime-10.0
apt-get install -y dotnet-sdk-11.0

# PowerShell is not available in the Ubuntu repositories
. /etc/os-release
wget -q https://packages.microsoft.com/config/ubuntu/$VERSION_ID/packages-microsoft-prod.deb -O /tmp/packages-microsoft-prod.deb
dpkg -i /tmp/packages-microsoft-prod.deb
rm /tmp/packages-microsoft-prod.deb
apt-get update

apt-get install -y powershell
