#!/usr/bin/env python3
"""App Store Connect API istemcisi (2026-12-19, Birdie Smash tool/asc/ekran_goruntuleri.py'deki Asc sınıfından uyarlandı).

Ortam: ASC_KEY_ID, ASC_ISSUER_ID, ASC_KEY_CONTENT (repo secret'ları). Anahtar hiçbir yere yazılmaz ya da basılmaz.
"""
import os
import time

import jwt  # PyJWT
import requests

API = "https://api.appstoreconnect.apple.com"
BUNDLE = "com.tennissmash.app"
DUZENLENEBILIR = {"PREPARE_FOR_SUBMISSION", "DEVELOPER_REJECTED", "REJECTED", "METADATA_REJECTED",
                  "INVALID_BINARY"}


def durum_of(s):
    at = s["attributes"]
    return at.get("appVersionState") or at.get("appStoreState") or at.get("state")


class Asc:
    def __init__(self):
        self._tok, self._exp = None, 0
        self.s = requests.Session()

    def _token(self):
        if time.time() > self._exp - 60:
            simdi = int(time.time())
            self._exp = simdi + 15 * 60
            self._tok = jwt.encode(
                {"iss": os.environ["ASC_ISSUER_ID"], "iat": simdi, "exp": self._exp, "aud": "appstoreconnect-v1"},
                os.environ["ASC_KEY_CONTENT"], algorithm="ES256",
                headers={"kid": os.environ["ASC_KEY_ID"], "typ": "JWT"})
        return self._tok

    def istek(self, yontem, yol, govde=None, izin=(200, 201, 204)):
        for deneme in range(4):
            r = self.s.request(yontem, API + yol, json=govde, headers={"Authorization": "Bearer " + self._token()})
            if r.status_code in (429, 500, 502, 503) and deneme < 3:
                time.sleep(5 * (deneme + 1))
                continue
            break
        if r.status_code not in izin:
            raise SystemExit(f"{yontem} {yol} -> {r.status_code}\n{r.text[:2000]}")
        return r.json() if r.content else {}

    def hepsi(self, yol):
        veri, sonraki = [], yol
        while sonraki:
            j = self.istek("GET", sonraki)
            veri += j.get("data", [])
            n = j.get("links", {}).get("next")
            sonraki = n[len(API):] if n else None
        return veri

    def uygulama(self):
        a = self.hepsi(f"/v1/apps?filter[bundleId]={BUNDLE}")
        if not a:
            raise SystemExit(f"{BUNDLE} App Store Connect'te yok")
        return a[0]
