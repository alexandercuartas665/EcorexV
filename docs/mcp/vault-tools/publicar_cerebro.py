# -*- coding: utf-8 -*-
"""Importa y PUBLICA un cerebro plantilla por la API de plataforma (ADR-0213), sin abrir el Super Admin.

Uso (despues de validar_vault.py y empaquetar_vault.py):
    python publicar_cerebro.py --tema general          # guia_ecorex (salida.local/guia-ecorex-vault.zip)
    python publicar_cerebro.py --tema flujos           # salida.local/vault-mcp-flujos.zip
    python publicar_cerebro.py --tema formularios      # salida.local/vault-mcp-formularios.zip
    python publicar_cerebro.py --tema marketing        # salida.local/vault-mcp-marketing.zip
    python publicar_cerebro.py --tema marketing --crear --nombre "Cerebro de marketing de ECOREX por IA"
                                                       # crea la plantilla (guia MCP del tema) si no existe, luego importa+publica
    python publicar_cerebro.py --plantilla <id|slug> --zip ruta.zip
    python publicar_cerebro.py --tema general --sin-publicar   # solo importa las notas (no siembra)
    python publicar_cerebro.py --listar                # plantillas con su version y tema

Variables de entorno (NUNCA en archivos; el token se genera en Super Admin -> Tokens de plataforma):
    ECOREX_PLATFORM_URL    p.ej. https://app2.bitcode.com.co
    ECOREX_PLATFORM_TOKEN  token de plataforma (ecx_...)
Solo libreria estandar."""
import argparse, json, os, sys, urllib.error, urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
ZIP_POR_TEMA = {
    "general": "guia-ecorex-vault.zip",
    "flujos": "vault-mcp-flujos.zip",
    "formularios": "vault-mcp-formularios.zip",
    "marketing": "vault-mcp-marketing.zip",
}


def llamar(metodo, url, token, cuerpo=None, tipo=None):
    req = urllib.request.Request(url, data=cuerpo, method=metodo)
    req.add_header("Authorization", "Bearer " + token)
    req.add_header("Accept", "application/json")
    req.add_header("User-Agent", "ecorex-vault-tools")
    if tipo:
        req.add_header("Content-Type", tipo)
    try:
        with urllib.request.urlopen(req, timeout=600) as r:
            return json.loads(r.read().decode("utf-8") or "{}")
    except urllib.error.HTTPError as e:
        texto = e.read().decode("utf-8", "replace")
        try:
            texto = json.loads(texto).get("error", texto)
        except ValueError:
            pass
        sys.exit("ERROR %s en %s %s: %s" % (e.code, metodo, url, texto))
    except urllib.error.URLError as e:
        sys.exit("ERROR de red en %s %s: %s" % (metodo, url, e.reason))


def main():
    ap = argparse.ArgumentParser(description="Publica un cerebro plantilla por la API de plataforma.")
    ap.add_argument("--tema", choices=sorted(ZIP_POR_TEMA))
    ap.add_argument("--plantilla", help="id o slug del cerebro plantilla (en vez de --tema)")
    ap.add_argument("--zip", help="ZIP del vault (por defecto el de salida.local/ segun el tema)")
    ap.add_argument("--crear", action="store_true",
                    help="crear la plantilla (guia MCP del tema) si no existe; requiere --tema y --nombre")
    ap.add_argument("--nombre", help="nombre de la plantilla a crear con --crear")
    ap.add_argument("--sin-publicar", action="store_true", help="solo importar las notas, no sembrar")
    ap.add_argument("--listar", action="store_true", help="listar las plantillas y salir")
    a = ap.parse_args()

    base = (os.environ.get("ECOREX_PLATFORM_URL") or "").rstrip("/")
    token = os.environ.get("ECOREX_PLATFORM_TOKEN") or ""
    if not base or not token:
        sys.exit("Faltan ECOREX_PLATFORM_URL y/o ECOREX_PLATFORM_TOKEN en el entorno.")
    api = base + "/api/platform"

    plantillas = llamar("GET", api + "/cerebros-plantilla", token).get("plantillas", [])
    if a.listar:
        for p in plantillas:
            print("%-40s v%-3s notas=%-3s tema=%-12s id=%s" % (p["nombre"][:40], p["version"], p["notas"], p.get("tema") or "-", p["id"]))
        return

    if a.plantilla:
        ref = a.plantilla
    elif a.tema:
        guias = [p for p in plantillas if p.get("guia_mcp") and (p.get("tema") or "general") == a.tema]
        if len(guias) == 0 and a.crear:
            if not a.nombre:
                sys.exit("--crear requiere --nombre (el nombre de la plantilla a crear).")
            cuerpo = json.dumps({"nombre": a.nombre, "guiaMcp": True, "tema": a.tema,
                                 "bloqueado": True, "destino": "all"}).encode("utf-8")
            c = llamar("POST", api + "/cerebros-plantilla", token, cuerpo, "application/json")
            print("Plantilla creada: %s (tema=%s) id=%s" % (c.get("nombre"), c.get("tema"), c.get("plantilla")))
            ref = c["plantilla"]
        elif len(guias) != 1:
            sys.exit("No hay una (y solo una) plantilla marcada como guia MCP del tema '%s'. Usa --plantilla o --crear --nombre." % a.tema)
        else:
            ref = guias[0]["id"]
    else:
        sys.exit("Indica --tema o --plantilla (o --listar).")

    ruta = a.zip or (os.path.join(HERE, "salida.local", ZIP_POR_TEMA[a.tema]) if a.tema else None)
    if not ruta or not os.path.isfile(ruta):
        sys.exit("No encuentro el ZIP: %s (corre empaquetar_vault.py primero o pasa --zip)." % ruta)
    with open(ruta, "rb") as f:
        datos = f.read()

    r = llamar("POST", "%s/cerebros-plantilla/%s/importar" % (api, ref), token, datos, "application/zip")
    print("Importadas %s notas en la plantilla %s" % (r.get("notas_importadas"), ref))
    if a.sin_publicar:
        print("(--sin-publicar: no se sembro en las empresas)")
        return

    r = llamar("POST", "%s/cerebros-plantilla/%s/publicar" % (api, ref), token)
    print("Publicada v%s. Resumen: %s" % (r.get("version"), json.dumps(r.get("resumen", {}))))
    for e in r.get("empresas", []):
        linea = "  %-28s %-14s nuevas=%s actualizadas=%s archivadas=%s" % (
            e["nombre"][:28], e["resultado"], e["nuevas"], e["actualizadas"], e["archivadas"])
        if e.get("error"):
            linea += "  ERROR: " + e["error"]
        print(linea)
    if any(e.get("error") for e in r.get("empresas", [])):
        sys.exit(2)


if __name__ == "__main__":
    main()
