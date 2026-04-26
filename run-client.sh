#!/bin/bash

# Default to step 1 if no argument is provided
STEP="1"

# Check if the argument is in the form 'step:N'
if [[ $1 == step:* ]]; then
  STEP="${1#step:}"
elif [[ -n $1 ]]; then
  STEP=$1
fi

echo ">>> Running MCP Client Harness - Step $STEP <<<"
dotnet run --project src/McpDemo.ClientHarness -- --step=$STEP
