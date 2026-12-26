#!/bin/bash
# Klangmotor in Edge ohne Fenster prüfen: bash netz/klang/pruefung/browser.sh
cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && EDGE_EXTRA="--use-fake-device-for-media-stream --use-fake-ui-for-media-stream --autoplay-policy=no-user-gesture-required" node webseite/werkzeug/knips.mjs netz/klang/pruefung/browser.mjs
