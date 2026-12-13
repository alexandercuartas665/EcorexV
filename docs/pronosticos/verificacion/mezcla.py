# Verificacion de la mezcla de los mejores (hasta 3) y de la simulacion a ciegas (ADR-0235).
# Calcula lo mismo que PronosticoMezcla.cs y PronosticoCiegas.cs, pero escrito aparte y sin mirar ese codigo: los numeros que
# imprime son los que espera PronosticoMezclaTests.cs. Usa cuatro metodos sencillos, para poder revisarlos a mano.
#   python mezcla.py

TEMPORADA = [0, 10, 25, 40, 30, 15, 0, -10, -20, -25, -15, -5]
A = [100 + 2 * i + TEMPORADA[i % 12] + (i * 7) % 5 for i in range(60)]
B = [5 * (40 + (i * 13) % 11 + (i % 3) * 4) for i in range(45)]
C = [9 + i % 4 for i in range(30)]  # muy corta para examinarla

METODOS = {
    "ultimo": lambda y, h: [y[-1]] * h,
    "promedio": lambda y, h: [sum(y) / len(y)] * h,
    "anio": lambda y, h: [y[len(y) - 12 + k % 12] for k in range(h)],
    "recta": lambda y, h: [y[-1] + (y[-1] - y[0]) / (len(y) - 1) * (k + 1) for k in range(h)],
}


def entreno(visto, anios):
    return visto[-anios * 12:]


def examen(visto, anios):
    """Por metodo: (unidades de error, unidades vendidas, epocas) en las tres epocas."""
    r = {m: [0.0, 0.0, 0] for m in METODOS}
    for atras in (12, 18, 24):
        corte = len(visto) - atras
        if corte < 24:
            continue
        real = visto[corte:corte + 12]
        for m, f in METODOS.items():
            p = f(entreno(visto[:corte], anios), 12)
            r[m][0] += sum(abs(a - b) for a, b in zip(real, p))
            r[m][1] += sum(real)
            r[m][2] += 1
    return r


def vecinos(articulos, anios):
    s = {m: [0.0, 0.0] for m in METODOS}
    for visto in articulos:
        for m, (e, v, n) in examen(visto, anios).items():
            s[m][0] += e
            s[m][1] += v
    return {m: e / v for m, (e, v) in s.items() if v > 0}


def mezcla(visto, anios, h, ve):
    ex = examen(visto, anios)
    nota = {m: (ex[m][0] / ex[m][1] * ex[m][2] + 2 * ve[m]) / (ex[m][2] + 2) if ex[m][1] > 0 else ve[m] for m in METODOS}
    tres = sorted(METODOS, key=lambda m: nota[m])[:3]
    tres = [m for m in tres if nota[m] <= nota[tres[0]] * 1.5]  # el que falle mucho mas que el mejor no entra
    ps = [METODOS[m](entreno(visto, anios), h) for m in tres]
    return tres, [sum(x) / len(tres) for x in zip(*ps)]


def error(real, p):
    return sum(abs(a - b) for a, b in zip(real, p)) / sum(real) * 100


for oculto, anios in ((12, 5), (6, 3), (18, 2)):
    ve = vecinos([x[:-oculto] for x in (A, B, C)], anios)
    for nombre, y in (("A", A), ("B", B), ("C", C)):
        visto, real = y[:-oculto], y[-oculto:]
        tres, p = mezcla(visto, anios, oculto, ve)
        print(oculto, anios, nombre, "+".join(tres), f"mezcla={error(real, p):.6f}",
              *(f"{m}={error(real, f(entreno(visto, anios), oculto)):.6f}" for m, f in METODOS.items()), f"p0={p[0]:.6f} pn={p[-1]:.6f}")
