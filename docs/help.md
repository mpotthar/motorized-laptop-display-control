# <img src="images/app-icon.png" width="32" alt=""> Help for the motorized display

[Home](../README.md) · [Guide](guide.md) · **Help** · [Privacy](privacy.md) · [Deutsch](de/help.md)

## Windows warns about the file

The app is not code-signed. Compare the checksum:

```powershell
Get-FileHash .\Display.zip
```

If it matches `SHA256.txt` from the release: **More info** → **Run anyway**.

## Messages

| Message | Solution |
|---|---|
| Motor locked | **Unlock** |
| Blocked at … | Remove the obstacle, then unlock |
| … not possible right now (code 5) | [Tablet and share](guide.md#tablet-and-share) |
| Movement refused by the device (error 2/2) | Set the lid to about 110° and try again |
| Lid only open … | Open the lid further |
| Lid too far open | Choose **Laptop**, then rotate |
| Target not reached after 25 seconds | Check whether something is in the way, then try again |
| Motor controller not found | Restart the laptop. Only the ThinkBook Plus G7 Auto Twist is supported |

## Hotkeys do not respond

- The app has to be running (icon next to the clock).
- **(in use)** means that another program uses the combination.

## Report a bug

[Create an issue](../../../issues/new/choose) and paste the details from **About and license** → **Copy diagnostics**.
