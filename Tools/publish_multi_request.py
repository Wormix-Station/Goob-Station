#!/usr/bin/env python3

import argparse
import requests
import os
import subprocess
import time
from typing import Iterable

DRY_RUN = os.environ.get("DRY_RUN", "").lower() in ("1", "true", "yes")
VERSION = os.environ["GITHUB_SHA"]
FORK_ID = os.environ['FORK_ID']

RELEASE_DIR = "release"

#
# CONFIGURATION PARAMETERS
# Forks should change these to publish to their own infrastructure.
#
ROBUST_CDN_URL = "https://cdn.wormix14.site/"

def get_publish_token() -> str:
    try:
        return os.environ["PUBLISH_TOKEN"]
    except KeyError:
        raise RuntimeError("PUBLISH_TOKEN is not set")


def simulate_publish(fork_id: str, version: str) -> None:
    print(f"[DRY RUN] Would publish version {version} to Robust.CDN fork '{fork_id}'")
    print(f"[DRY RUN]   engine version: {get_engine_version()}")
    files = list(get_files_to_publish())
    print(f"[DRY RUN]   files to upload ({len(files)}):")
    for file in files:
        print(f"[DRY RUN]     - {file}")
    print("[DRY RUN] Skipping all network calls to Robust.CDN.")


def post_with_retry(session, url, *, fatal_statuses=(), **kwargs):
    """POST with retries. Fatal on 4xx in fatal_statuses or any other 4xx; retries ConnectionError/Timeout/5xx."""
    for attempt in range(4):
        try:
            resp = session.post(url, **kwargs)
        except (requests.ConnectionError, requests.Timeout) as e:
            error = str(e)
        else:
            status = resp.status_code
            # Fatal: bad token, unknown fork, file conflict... retrying will not help.
            if 400 <= status < 500 or status in fatal_statuses:
                raise RuntimeError(f"POST {url} failed: HTTP {status}: {resp.text}")
            if status < 400:
                return resp
            error = f"HTTP {status}: {resp.text}"
        print(f"POST {url} failed (attempt {attempt + 1}/4): {error}")
        if attempt < 3:
            time.sleep(15 * 2 ** attempt)
    raise RuntimeError(f"POST {url} failed after 4 attempts: {error}")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--fork-id", default=FORK_ID)

    args = parser.parse_args()
    fork_id = args.fork_id


    if DRY_RUN:
        simulate_publish(fork_id, VERSION)
        return

    session = requests.Session()
    session.headers = {
        "Authorization": f"Bearer {get_publish_token()}",
    }

    print(f"Starting publish on Robust.Cdn for version {VERSION}")

    for attempt in range(3):
        if attempt:
            print(f"Restarting publish (attempt {attempt + 1}/3)...")

        start_data = {
            "version": VERSION,
            "engineVersion": get_engine_version(),
        }
        start_headers = {
            "Content-Type": "application/json"
        }
        # Fatal errors here (bad token, unknown fork, ...) propagate without restarting the publish.
        post_with_retry(
            session,
            f"{ROBUST_CDN_URL}fork/{fork_id}/publish/start",
            json=start_data,
            headers=start_headers,
            timeout=(30, 120),
        )
        print("Publish successfully started, adding files...")

        upload_failed = False
        for file in get_files_to_publish():
            size_mb = os.path.getsize(file) / (1024 * 1024)
            print(f"Publishing {file} ({size_mb:.1f} MB)")
            started = time.monotonic()
            try:
                with open(file, "rb") as f:
                    headers = {
                        "Content-Type": "application/octet-stream",
                        "Robust-Cdn-Publish-File": os.path.basename(file),
                        "Robust-Cdn-Publish-Version": VERSION
                    }
                    resp = session.post(
                        f"{ROBUST_CDN_URL}fork/{fork_id}/publish/file",
                        data=f,
                        headers=headers,
                        timeout=(30, 300),
                    )
                if not 200 <= resp.status_code < 300:
                    raise RuntimeError(f"HTTP {resp.status_code}: {resp.text}")
            except Exception as e:
                print(f"Failed to publish {file}: {e}")
                upload_failed = True
                break
            elapsed = time.monotonic() - started
            speed = size_mb / elapsed if elapsed > 0 else 0.0
            print(f"Done in {elapsed:.0f}s ({speed:.1f} MB/s)")

        if upload_failed:
            # A partially uploaded file cannot be resumed, the publish has to be restarted.
            time.sleep(30)
            continue

        print("Successfully pushed files, finishing publish...")

        finish_data = {
            "version": VERSION
        }
        finish_headers = {
            "Content-Type": "application/json"
        }
        post_with_retry(
            session,
            f"{ROBUST_CDN_URL}fork/{fork_id}/publish/finish",
            json=finish_data,
            headers=finish_headers,
            timeout=(30, 120),
        )

        print("SUCCESS!")
        return

    raise RuntimeError("Publish failed after 3 attempts")


def get_files_to_publish() -> Iterable[str]:
    for file in os.listdir(RELEASE_DIR):
        yield os.path.join(RELEASE_DIR, file)


def get_engine_version() -> str:
    proc = subprocess.run(["git", "describe","--tags", "--abbrev=0"], stdout=subprocess.PIPE, cwd="RobustToolbox", check=True, encoding="UTF-8")
    tag = proc.stdout.strip()
    assert tag.startswith("v")
    return tag[1:] # Cut off v prefix.


if __name__ == '__main__':
    main()
