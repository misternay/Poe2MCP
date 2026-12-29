import asyncio
import json
import subprocess
import sys
import time
from pathlib import Path

_busy = asyncio.Lock()
_resume_at = 0.0


def clipboard_text() -> str | None:
    if sys.platform != "win32":
        return None
    import pywintypes
    import win32clipboard

    try:
        win32clipboard.OpenClipboard()
        try:
            if win32clipboard.IsClipboardFormatAvailable(win32clipboard.CF_UNICODETEXT):
                return win32clipboard.GetClipboardData(win32clipboard.CF_UNICODETEXT)
        finally:
            win32clipboard.CloseClipboard()
    except pywintypes.error:
        return None
    return None


async def check(worker: Path, rates_cache: Path, item_text: str | None, league: str | None) -> dict:
    global _resume_at

    use_clipboard = item_text is None
    if use_clipboard:
        item_text = clipboard_text()
    if not isinstance(item_text, str) or len(item_text) > 32000 or "Rarity:" not in item_text or "--------" not in item_text:
        return {
            "status": "invalid_item",
            "hint": "Copy an English PoE2 equipment tooltip with Ctrl+C or pass the full item text."
        }
    if league is not None and (not league.strip() or len(league) > 100):
        return {"status": "invalid_league", "hint": "Specify the league name as shown on the Trade site."}
    if not worker.is_file():
        return {"status": "worker_missing", "hint": "Install the complete Poe2MCP package, including its Server/Market directory."}
    if _busy.locked():
        return {"status": "busy", "hint": "A price check is in progress. Try again when it finishes."}
    if _resume_at > time.monotonic():
        return {"status": "rate_limited", "retry_after_seconds": int(_resume_at - time.monotonic()) + 1}

    async with _busy:
        process = None
        try:
            process = await asyncio.create_subprocess_exec(
                str(worker), str(rates_cache), stdin=asyncio.subprocess.PIPE,
                stdout=asyncio.subprocess.PIPE, stderr=asyncio.subprocess.DEVNULL,
                creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0),
            )
            request = json.dumps({"item_text": item_text, "league": league}).encode("utf-8")
            output, _ = await asyncio.wait_for(process.communicate(request), timeout=45)
            if process.returncode:
                return {"status": "worker_unavailable", "hint": "Check the Poe2MCP installation and .NET 10 x64 runtime."}
            response = json.loads(output)
            result = response["result"]
            delay = response["retry_after_seconds"]
            if delay:
                _resume_at = time.monotonic() + delay
                result["retry_after_seconds"] = delay
            result["source"] = "windows_clipboard" if use_clipboard else "provided_item_text"
            return result
        except TimeoutError:
            return {"status": "timeout", "hint": "Trade did not respond in time. Try again."}
        except (OSError, ValueError, TypeError, KeyError):
            return {"status": "worker_error", "hint": "Poe2MCP could not run the Trade search worker."}
        finally:
            if process is not None and process.returncode is None:
                try:
                    process.kill()
                except ProcessLookupError:
                    pass
                await process.wait()
