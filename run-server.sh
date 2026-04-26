#!/bin/bash

# Default to HTTP mode
MODE="http"

if [ "$1" = "--stdio" ]; then
  MODE="stdio"
fi

if [ -f .env ]; then
  set -a
  source .env
  set +a
fi

echo ">>> Starting MCP Demo Server ($MODE mode) <<<"

if [ "$MODE" = "stdio" ]; then
  dotnet run --project src/McpDemo.Server -- --stdio
else
  dotnet run --project src/McpDemo.Server
fi
