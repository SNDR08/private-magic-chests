#!/usr/bin/env bash
# Isolated test copies only. Never pass a game directory.
set -euo pipefail
out=$(realpath "$1")
cd "$(dirname "$0")/.."
project=$(mktemp -d)
trap 'rm -rf -- "$project"' EXIT
hash=$(printf fixture | sha256sum | cut -d' ' -f1)
sed "s/189a2b130a91ebcd87a5735c48e54ec6f6e29f8c91db6d49c3fece672add8478/$hash/" setup/Install.cs > "$project/Install.cs"
cp updater/UpdateCore.cs tests/SmartInstallTests.cs "$project/"
cat > "$project/Test.csproj" <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <OutputType>Exe</OutputType>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <NoWarn>CA1416</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <EmbeddedResource Include="$(Payload)/files.sha256" LogicalName="checksums"/>
    <EmbeddedResource Include="$(Payload)/R4-files.sha256" LogicalName="revision4"/>
    <EmbeddedResource Include="$(History)/files.sha256" LogicalName="original"/>
    <EmbeddedResource Include="$(History)/H1-files.sha256" LogicalName="revision1"/>
    <EmbeddedResource Include="$(History)/H2-files.sha256" LogicalName="revision2"/>
    <EmbeddedResource Include="$(History)/H3-files.sha256" LogicalName="revision3"/>
    <EmbeddedResource Include="$(Payload)/previous.bin" LogicalName="restore" Condition="'$(Edition)'=='small'"/>
    <EmbeddedResource Include="$(Payload)/update.bin" LogicalName="client" Condition="'$(Edition)'=='small'"/>
    <EmbeddedResource Include="$(Payload)/client.bin" LogicalName="client" Condition="'$(Edition)'=='full'"/>
  </ItemGroup>
</Project>
XML
for edition in full small; do
  dotnet build "$project/Test.csproj" -t:Rebuild -c Release -p:Payload="$out" -p:History="$PWD/legacy" -p:Edition="$edition"
  dotnet "$project/bin/Release/net10.0/Test.dll" "$out"
done
