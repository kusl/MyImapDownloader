#!/bin/bash
set -euo pipefail

GITHUB_REPO="kusl/MyImapDownloader"
TOOLS=("MyEmailSearch" "MyImapDownloader")
INSTALL_BASE="/opt"
BIN_DIR="/usr/local/bin"
CONFIG_FILE="appsettings.json"

WORK_DIR="$(mktemp -d)"
trap 'rm -rf "$WORK_DIR"' EXIT

fail() {
    echo "❌ Error: $1" >&2
    exit 1
}

check_deps() {
    echo "--> Checking for dependencies..."
    local dep
    for dep in curl jq unzip sha256sum; do
        command -v "$dep" > /dev/null || fail "$dep is required. Install it with your package manager."
    done
}

install_tool() {
    local tool="$1"
    local release_json="$2"
    local latest_version="$3"

    local name="${tool,,}"
    local install_dir="$INSTALL_BASE/$name"
    local stage="$WORK_DIR/$name"
    local current_version="0.0.0"
    if [[ -f "$install_dir/.version" ]]; then
        current_version="$(< "$install_dir/.version")"
    fi

    echo "=========================================="
    echo "Processing: $tool"
    echo "Installed:  $current_version"
    echo "Latest:     $latest_version"
    echo "=========================================="

    if [[ "$current_version" == "$latest_version" ]]; then
        echo "✅ $tool is already up to date."
        return
    fi

    local asset
    asset="$(jq -c --arg prefix "$tool-linux-x64-" \
        'first(.assets[] | select(.name | startswith($prefix) and endswith(".zip")))' <<< "$release_json")"
    [[ -n "$asset" ]] || fail "Could not find a linux-x64 asset for $tool in this release."

    local url digest
    url="$(jq -r '.browser_download_url' <<< "$asset")"
    digest="$(jq -r '.digest // empty' <<< "$asset")"

    echo "--> Downloading $url"
    mkdir -p "$stage"
    curl -fL --retry 3 --progress-bar -o "$stage/download.zip" "$url"

    if [[ "$digest" == sha256:* ]]; then
        echo "--> Verifying SHA-256 digest..."
        sha256sum --check --quiet <<< "${digest#sha256:}  $stage/download.zip" \
            || fail "The download of $tool does not match its published digest."
    else
        echo "--> This release publishes no digest; skipping verification."
    fi

    unzip -q "$stage/download.zip" -d "$stage/extract"
    [[ -f "$stage/extract/$tool" ]] || fail "Binary $tool not found in zip."

    echo "--> Deploying to $install_dir..."
    sudo mkdir -p "$install_dir"
    sudo install -m 755 "$stage/extract/$tool" "$install_dir/$tool.new"
    sudo mv -f "$install_dir/$tool.new" "$install_dir/$tool"

    if [[ -f "$install_dir/$CONFIG_FILE" ]]; then
        echo "--> Keeping existing $CONFIG_FILE"
    elif [[ -f "$stage/extract/$CONFIG_FILE" ]]; then
        sudo install -m 644 "$stage/extract/$CONFIG_FILE" "$install_dir/$CONFIG_FILE"
    fi

    echo "--> Creating wrapper script in $BIN_DIR/$name"
    cat > "$stage/wrapper.sh" << WRAPPER
#!/bin/bash
export DOTNET_BUNDLE_EXTRACT_BASE_DIR="\${HOME}/.cache/${name}_bundle"
exec "$install_dir/$tool" "\$@"
WRAPPER
    sudo install -m 755 "$stage/wrapper.sh" "$BIN_DIR/$name"

    echo "$latest_version" | sudo tee "$install_dir/.version" > /dev/null
    echo "✅ Successfully updated $tool"
}

check_deps

echo "--> Fetching release info for $GITHUB_REPO..."
RELEASE_JSON="$(curl -fsSL --retry 3 "https://api.github.com/repos/$GITHUB_REPO/releases/latest")" \
    || fail "Could not fetch release info."
LATEST_TAG="$(jq -r '.tag_name // empty' <<< "$RELEASE_JSON")"
LATEST_VERSION="${LATEST_TAG#rolling-build-}"
[[ -n "$LATEST_VERSION" ]] || fail "Could not determine latest version."

for tool in "${TOOLS[@]}"; do
    install_tool "$tool" "$RELEASE_JSON" "$LATEST_VERSION"
done

echo "**************************************************"
echo "  Update Process Finished."
echo "**************************************************"
