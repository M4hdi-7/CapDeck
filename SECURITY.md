# Security

## Reporting a problem

Please report security problems privately through GitHub: on this repository's **Security** tab, choose **Report a vulnerability**. Don't open a public issue for them. You'll get an answer as soon as possible.

## How CapDeck is meant to be used

- CapDeck is for your own PC and phone on a network you trust, such as your home Wi-Fi set to **Private** in Windows.
- The phone talks to the PC over plain HTTP on your local network. Anyone who can watch that network could see the pairing key and then press your keys or type on your PC. That's why the installer only allows connections on private networks, and why CapDeck shouldn't be used on café, hotel or other shared Wi-Fi.
- Every phone request needs the pairing key. The editor, the pairing page, the Spotify login and the Claude Code hooks only answer the PC itself, and requests that arrive under another site's name are refused (protection against DNS rebinding).
- To change the pairing key, delete the `"key"` line in `%APPDATA%\CapDeck\settings.json`, restart CapDeck and pair the phone again.
