# Optional: a self-hosted apt repository

The Jenkins pipeline attaches the `.deb` to each GitHub Release (or, with the folder update
source, copies it into the `linux/` folder beside the channels). That is enough for a manual
`sudo apt install ./DMNSN.Templates.AvaloniaApplication_X.Y.Z_amd64.deb`. If you also want
`apt update && apt upgrade` to pick up new releases, publish a signed apt repository.

The cheapest host is a `gh-pages` branch on the same repo (GitHub Pages is free for public repos).
An internal static host reachable over HTTPS works the same way.

## One-time setup

1. **Generate a signing key** on your workstation:

   ```bash
   gpg --batch --gen-key <<'EOF'
   %echo Generating apt-repo signing key
   Key-Type: RSA
   Key-Length: 4096
   Key-Usage: sign
   Name-Real: <App> Release Signing
   Name-Email: noreply@example.com
   Expire-Date: 2y
   Passphrase: <LONG PASSPHRASE>
   %commit
   EOF
   gpg --list-secret-keys --keyid-format LONG          # note the 40-char fingerprint
   gpg --armor --export-secret-keys <KEYID> > apt-signing.private.asc
   gpg --armor --export <KEYID>             > repo-signing.gpg
   ```

2. **Store three Jenkins credentials** (Secret text): `apt-gpg-private-key` (contents of
   `apt-signing.private.asc`), `apt-gpg-passphrase`, `apt-gpg-key-id`. Then `shred -u
   apt-signing.private.asc` - the in-keyring copy is your backup.

3. **Bootstrap the host** (gh-pages example):

   ```bash
   git checkout --orphan gh-pages && git rm -rf .
   cp /path/to/repo-signing.gpg .
   touch .nojekyll
   git add . && git commit -m "chore(apt): bootstrap gh-pages" && git push origin gh-pages
   ```
   Enable Pages: Settings -> Pages -> Deploy from branch -> `gh-pages` / root.

## CI stage (add to `cicd/jenkins/Jenkinsfile`, after `Release`)

A stage gated on a `APT_REPO_ENABLED` env flag that, on a release build:

1. checks out the host branch into `site/`,
2. copies the new `.deb` into `site/pool/main/`,
3. `apt-ftparchive packages pool/main > dists/stable/main/binary-amd64/Packages` (+ `.gz`, `.xz`),
4. `apt-ftparchive release dists/stable > dists/stable/Release`,
5. signs it: `gpg --default-key <KEYID> --detach-sign --armor -o dists/stable/Release.gpg
   dists/stable/Release` and `gpg --clearsign -o dists/stable/InRelease dists/stable/Release`
   (pass the passphrase on fd 0, never as an argument),
6. commits and pushes `site/`.

## End-user instructions

```bash
sudo install -d /etc/apt/keyrings
curl -fsSL https://<host>/repo-signing.gpg | sudo gpg --dearmor -o /etc/apt/keyrings/<pkg>.gpg
echo "deb [arch=amd64 signed-by=/etc/apt/keyrings/<pkg>.gpg] https://<host>/ stable main" \
  | sudo tee /etc/apt/sources.list.d/<pkg>.list
sudo apt update && sudo apt install <pkg>
```

`<pkg>` is the lowercased project name (the dpkg package id from `packaging/linux/control.template`).
