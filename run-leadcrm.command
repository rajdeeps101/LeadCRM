#!/bin/zsh -l
cd "$(dirname "$0")"
export PATH="$PATH:/usr/local/share/dotnet:$HOME/.dotnet:/opt/homebrew/bin:/usr/local/bin"
if ! command -v dotnet >/dev/null; then echo ".NET SDK not found. Install .NET 8 from https://dotnet.microsoft.com/download"; read; exit 1; fi
dotnet --version
dotnet run --project src/LeadCrm.Api --urls http://localhost:5092 2>&1 | tee "$HOME/.leadcrm-run.log"
