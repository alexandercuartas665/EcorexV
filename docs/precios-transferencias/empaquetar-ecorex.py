"""Arma los dos ZIP para la API de plataforma de ECOREX: maqueta+simulador+manuales y cerebro (notas .md).

Uso: python -I empaquetar-ecorex.py <carpeta-notas-vault> <carpeta-salida> [--firma REGEX]
  --firma: expresion con el nombre del cliente; en las notas se cambia por "la firma".
No sube nada. No modifica el vault: limpia sobre copias en memoria.
"""
import os, re, sys, zipfile

AQUI = os.path.dirname(os.path.abspath(__file__))
vault, salida = sys.argv[1], sys.argv[2]
firma = sys.argv[sys.argv.index('--firma') + 1] if '--firma' in sys.argv else None
URL = 'https://app2.bitcode.com.co/maqueta/precios-transferencia'

# ---- 1. maqueta + manuales
zm = os.path.join(salida, 'precios-transferencia.zip')
n = 0
with zipfile.ZipFile(zm, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for f in ('index.html', 'INFORME-PRECIOS-TRANSFERENCIA.html'):
        z.write(os.path.join(AQUI, f), f); n += 1
    for base in ('maqueta', 'manual'):
        for r, ds, fs in os.walk(os.path.join(AQUI, base)):
            for f in sorted(fs):
                if f.startswith(('.', '_')) or not f.endswith(('.html', '.js', '.css', '.svg', '.png')):
                    continue
                p = os.path.join(r, f)
                z.write(p, os.path.relpath(p, AQUI).replace('\\', '/')); n += 1
print('maqueta:', n, 'archivos,', round(os.path.getsize(zm) / 1048576, 1), 'MB')

# ---- 2. cerebro
def leer(p):
    return open(p, encoding='utf-8-sig').read().replace('\r\n', '\n')

notas = {}
for r, ds, fs in os.walk(vault):
    ds[:] = [d for d in ds if not d.startswith(('manual-simulado', 'maqueta-', '.'))]
    for f in fs:
        if f.endswith('.md'):
            p = os.path.join(r, f)
            notas[os.path.relpath(p, vault).replace('\\', '/')] = leer(p)

# las notas de casos salen de la version vigente del repo
def del_repo(prefijo, archivo):
    k = next(x for x in notas if x.startswith(prefijo))
    m = re.match(r'---\n.*?\n---\n', notas[k], re.S)
    notas[k] = (m.group(0) + '\n' if m else '') + leer(os.path.join(AQUI, archivo))

del_repo('19 - ', 'CASOS-SIMULADOR-MAQUETA.md')
del_repo('20 - ', 'CASOS-DE-USO.md')
del_repo('21 - ', 'RESULTADOS-CASOS.md')
del_repo('22 - ', 'HISTORIAS-NOVEDADES.md')
notas['23 - Auditoria de simulaciones PT.md'] = leer(os.path.join(AQUI, 'AUDITORIA-SIMULACIONES.md'))
notas['24 - Maqueta simulador y manuales PT.md'] = f'''# Maqueta, simulador y manuales PT

Todo es **simulacion** con datos ficticios, al dia con el modulo real (en construccion, sin publicar) al 2027-01-02.

| Que | Enlace |
|---|---|
| Portada | {URL}/index.html |
| Maqueta navegable (con simulador en vivo) | {URL}/maqueta/index.html |
| Simulador paso a paso | {URL}/manual/simulador.html |
| Manual de casos de uso y novedades | {URL}/manual/index.html |
| Informe de avance y estimacion | {URL}/INFORME-PRECIOS-TRANSFERENCIA.html |

Notas relacionadas: [[00 - Vision Precios de Transferencia]], [[19 - Casos de uso simulados PT]],
[[20 - Banco de casos manual simulado PT]], [[21 - Resultados casos manual simulado PT]],
[[22 - Historias de novedades PT]] y [[23 - Auditoria de simulaciones PT]].
'''

def limpiar(t):
    t = re.sub(r'[A-Z]:\\(?:Users|Desarrollo)[^`\n]*', lambda m: '<ruta local>' + (', ' + m.group(0).split(', ', 1)[1] if ', ' in m.group(0) else ''), t)
    t = re.sub(r'`\.\.\.\\Bitcode\\[^`\n]*`', '`<ruta local>`', t)
    if firma:
        t = re.sub(r'(?m)((?:^|[|:>] |\. )\**)(?:' + firma + ')', r'\1La firma', t)
        t = re.sub(r'\bde (?:' + firma + ')', 'de la firma', t)
        t = re.sub(r'(?i)\b(requerimiento|portal|concepto|proceso|roles|necesidad|temporada) (?:' + firma + ')', r'\1 de la firma', t)
        t = re.sub(r'la firma \((?:' + firma + r')\)', 'la firma', t)
        t = re.sub(r'firma\*\* ?\n?\((?:' + firma + '), que', 'firma**, que', t)
        t = re.sub(r'(?<=-)(?:' + firma + ')', 'firma', t)
        t = re.sub(firma, 'la firma', t)
        t = t.replace('La firma es una **firma de asesoria**', 'El cliente es una **firma de asesoria**').replace('Firma la firma', 'La firma')
    return t

k00 = next(x for x in notas if x.startswith('00 - '))
notas[k00] = notas[k00].replace('los 60 casos', 'los 351 casos')

limpias = {}
for k, v in notas.items():
    limpias[limpiar(k)] = limpiar(v)
# la plataforma omite las notas de mas de 200.000 caracteres: la que se pase se parte por secciones
TOPE = 190000
for k in [x for x, v in limpias.items() if len(v) > TOPE]:
    partes = ['']
    for s in re.split(r'(?m)^(?=## )', limpias[k]):
        if partes[-1] and len(partes[-1]) + len(s) > TOPE:
            partes.append('')
        partes[-1] += s
    base = os.path.basename(k)[:-3]
    nombres = [base] + [f'{base} (parte {i})' for i in range(2, len(partes) + 1)]
    for i, t in enumerate(partes):
        otras = 'Esta nota va en %d partes: %s.\n\n' % (len(partes), ', '.join('[[%s]]' % x for x in nombres))
        limpias[os.path.join(os.path.dirname(k), nombres[i] + '.md')] = ('# ' + nombres[i] + '\n\n' + otras + t) if i else t.replace('\n## ', '\n' + otras + '## ', 1)
zc = os.path.join(salida, 'cerebro-precios-transferencia.zip')
with zipfile.ZipFile(zc, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for k in sorted(limpias):
        z.writestr(k, limpias[k].encode('utf-8'))
print('cerebro:', len(limpias), 'notas,', round(os.path.getsize(zc) / 1024), 'KB, nota mas larga', max(map(len, limpias.values())))

# ---- 3. revision
titulos = {os.path.basename(k)[:-3] for k in limpias}
rotos = set()
for k, v in limpias.items():
    for l in re.findall(r'\[\[([^\]]+)\]\]', v):
        t = re.split(r'\\?\||#', l)[0].strip().split('/')[-1]
        if t not in titulos:
            rotos.add((k[:40], t))
print('enlaces sin nota:', sorted(rotos))
malo = (firma + '|' if firma else '') + r'[A-Z]:\\(?:Users|Desarrollo)|ecx_[A-Za-z0-9]|ghp_|sk-[A-Za-z0-9]{12}|OneDrive'
print('por limpiar:', sorted({(k[:50], m.group(0)) for k, v in limpias.items() for m in re.finditer(malo, k + '\n' + v)}))
