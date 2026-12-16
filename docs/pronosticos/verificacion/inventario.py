# Verificacion del motor de inventario (ADR-0236). Calcula lo mismo que PronosticoInventario.cs, pero escrito aparte a partir
# de la descripcion del ADR (dia por dia con el calendario, sin atajos): los numeros que imprime son los que espera
# PronosticoInventarioTests.cs.
#   python inventario.py
import calendar
import math
from datetime import date, timedelta

Z = {80: 0.84, 85: 1.04, 90: 1.28, 95: 1.64, 98: 2.05, 99: 2.33}
HOY = date(2026, 12, 11)
PRIMER = date(2026, 12, 1)
P = [310, 279, 140, 155, 150, 124, 120, 93, 62, 60, 310, 300]


def dia(p, primer, d):
    """Lo que se vende un dia cualquiera: la parte que le toca de su mes."""
    i = (d.year - primer.year) * 12 + d.month - primer.month
    if i >= len(p):
        return sum(p) / 365 * 12 / len(p)
    return p[i] / calendar.monthrange(d.year, d.month)[1]


def demanda(p, primer, hoy, dias):
    return sum(dia(p, primer, hoy + timedelta(k)) for k in range(dias))


def reponer(p, primer, hoy, dias, nivel, error, disp, cada=0):
    mes = demanda(p, primer, hoy, 90) / 3
    mientras = demanda(p, primer, hoy, dias)
    reserva = Z[nivel] * (0.2 * mes if error is None else error) * 1.25 * math.sqrt(max(0.3, (dias + cada) / 30))
    if cada > 0:  # ADR-0245: lo de hoy dura hasta que llegue el pedido siguiente
        todo = demanda(p, primer, hoy, dias + cada)
        punto = math.ceil(todo + reserva - 1e-6)
        return mes, mientras, reserva, punto, None if disp is None else max(0, math.ceil(todo + reserva - disp - 1e-6))
    punto = math.ceil(mientras + reserva - 1e-6)
    sug = None if disp is None else 0 if disp >= punto else max(0, math.ceil(mientras + reserva + mes - disp - 1e-6))
    return mes, mientras, reserva, punto, sug


def probar(antes, real, p, primer, dias, nivel, cada=0):
    """Los dos modos de comprar, dia por dia. Devuelve por mes: vendido, dias sin, perdido y bodega promedio de cada modo."""
    y = antes[-12 - 3:]
    errores = [abs(antes[t] - sum(antes[t - 3:t]) / 3) for t in range(max(3, len(antes) - 12), len(antes))]
    error = sum(errores) / len(errores)
    salida = {}
    for modo in ("antes", "pronostico"):
        hay = sum(antes[-6:]) / 6 * 1.2
        llegan = {}
        meses = [[0, 0.0, 0.0] for _ in real]
        d = primer
        n = 0
        while True:
            i = (d.year - primer.year) * 12 + d.month - primer.month
            if i >= len(real):
                break
            largo = calendar.monthrange(d.year, d.month)[1]
            hay += llegan.pop(n, 0)
            if n % (cada or 7) == 0:
                tiene = hay + sum(llegan.values())
                if modo == "antes":
                    anterior = antes[-1] if i == 0 else real[i - 1]
                    pide = anterior if tiene < anterior / 30 * (dias + cada) else 0
                else:
                    pide = reponer(p, primer, d, dias, nivel, error, tiene, cada)[4]
                if pide > 0:
                    llegan[n + dias] = pide
            quieren = real[i] / largo
            if quieren - hay > 1e-9:
                meses[i][0] += 1
                meses[i][1] += quieren - hay
            hay = max(0, hay - quieren)
            meses[i][2] += hay / largo
            d += timedelta(1)
            n += 1
        salida[modo] = meses
    return salida


if __name__ == "__main__":
    for caso in [(15, 95, 40, 200), (45, 98, None, 500), (15, 90, 10, 400), (400, 80, 25, None), (3, 99, 60, -20)]:
        dias, nivel, error, disp = caso
        print(caso, ["%.4f" % x if isinstance(x, float) else x for x in reponer(P, PRIMER, HOY, dias, nivel, error, disp)])
    for caso in [(7, 98, 40, 60, 15), (7, 90, None, 500, 15), (15, 95, 40, 200, 30), (15, 95, 40, None, 7)]:
        dias, nivel, error, disp, cada = caso
        print("cada", cada, caso[:4], ["%.4f" % x if isinstance(x, float) else x for x in reponer(P, PRIMER, HOY, dias, nivel, error, disp, cada)])
    antes = [100 + 10 * ((i * 7) % 5) + 30 * (i % 12 in (10, 11)) for i in range(36)]
    real = [140, 90, 160, 80, 200, 120, 60, 150, 170, 110, 260, 280]
    p = [135, 100, 150, 100, 170, 120, 90, 140, 150, 120, 220, 240]
    for cada in (0, 15):
      r = probar(antes, real, p, date(2025, 12, 1), 20, 95, cada)
      for modo, meses in r.items():
        print(cada, modo, "dias", sum(m[0] for m in meses), "perdido %.4f" % sum(m[1] for m in meses), "bodega %.4f" % (sum(m[2] for m in meses) / 12), [m[0] for m in meses])
