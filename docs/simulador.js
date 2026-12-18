"use strict";

const $ = (id) => document.getElementById(id);
const { rad, critico, brewster, calcular, angulosCurva } = Fresnel;
const formatos = new Map();
function numero(valor, decimales = 2) {
  if (!formatos.has(decimales)) {
    formatos.set(decimales, new Intl.NumberFormat("es", {
      minimumFractionDigits: decimales, maximumFractionDigits: decimales, useGrouping: false
    }));
  }
  return formatos.get(decimales).format(valor);
}
const grados = (valor, decimales) => numero(valor, decimales) + "°";
const porcentaje = (valor, decimales = 1) => numero(valor * 100, decimales) + " %";
const ejemplos = [
  { nombre: "Personalizado" },
  { nombre: "Aire → vidrio" },
  { nombre: "Aire → agua", n2: 1.33 },
  { nombre: "Vidrio → aire · reflexión total", n1: 1.5, n2: 1, angulo: 50 },
  { nombre: "Brewster · aire → vidrio", angulo: Math.round(brewster(1, 1.5) * 100) / 100, modo: "p" },
  { nombre: "Aire → acrílico", n2: 1.49 },
  { nombre: "Aire → diamante", n2: 2.42 },
  { nombre: "Diamante → aire · reflexión total", n1: 2.42, n2: 1, angulo: 30 },
  { nombre: "Espejo ideal", espejo: true }
];
const estado = { n1: 1, n2: 1.5, angulo: 35, modo: "sin", espejo: false };
const rayos = $("rayos");
const curvas = $("curvas");
const movimiento = matchMedia("(prefers-reduced-motion: reduce)");
const colores = { i: "#87b6ff", r: "#ffb482", t: "#65dfbc", texto: "#cad9eb", rejilla: "#32475f" };
let onda;
let muestras = [];
let claveCurva = "";
let fase = 0;
let fotograma;
let ultimoTiempo;

ejemplos.forEach(({ nombre }, i) => $("experimento").add(new Option(nombre, i)));

function aplicarEjemplo(i) {
  if (!i) return;
  const { n1 = 1, n2 = 1.5, angulo = 35, modo = "sin", espejo = false } = ejemplos[i];
  Object.assign(estado, { n1, n2, angulo, modo, espejo });
  $("experimento").value = i;
  for (const campo of ["n1", "n2", "angulo"]) $(campo).value = numero(estado[campo]);
  $("polarizacion").value = modo;
  $("espejo").checked = espejo;
  actualizar();
}

function marcarPersonalizado() {
  if (!estado.espejo) $("experimento").value = "0";
}

function ajustar(valor, min, max) {
  return Math.round(Math.min(max, Math.max(min, valor)) * 100) / 100;
}

function elegirAngulo(valor) {
  estado.angulo = ajustar(valor, 0, 89.9);
  $("angulo").value = numero(estado.angulo);
  marcarPersonalizado();
  actualizar();
}

for (const [campo, min, max] of [["n1", 1, 5], ["n2", 1, 5], ["angulo", 0, 89.9]]) {
  const entrada = $(campo);
  function leer(confirmar) {
    const texto = entrada.value.trim();
    const valor = /^[+-]?(?:\d+(?:[.,]\d*)?|[.,]\d+)$/.test(texto)
      ? Number(texto.replace(",", ".")) : NaN;
    if (!Number.isNaN(valor) && (confirmar || (valor >= min && valor <= max))) {
      const nuevo = ajustar(valor, min, max);
      if (nuevo !== estado[campo]) {
        estado[campo] = nuevo;
        marcarPersonalizado();
        actualizar();
      }
    }
    if (confirmar) entrada.value = numero(estado[campo]);
  }
  entrada.addEventListener("input", () => leer(false));
  entrada.addEventListener("blur", () => leer(true));
  entrada.addEventListener("keydown", (evento) => {
    if (evento.key === "Enter") leer(true);
  });
}

$("experimento").addEventListener("change", (e) => aplicarEjemplo(Number(e.target.value)));
$("polarizacion").addEventListener("change", (e) => {
  estado.modo = e.target.value;
  marcarPersonalizado();
  actualizar();
});
$("deslizador").addEventListener("input", (e) => elegirAngulo(Number(e.target.value)));
$("espejo").addEventListener("change", (e) => {
  estado.espejo = e.target.checked;
  $("experimento").value = estado.espejo ? String(ejemplos.length - 1) : "0";
  actualizar();
});
$("restablecer").addEventListener("click", () => {
  $("animacion").checked = !movimiento.matches;
  aplicarEjemplo(1);
  configurarAnimacion();
});
$("ver-formulas").addEventListener("click", () => {
  const visible = $("formulas").hidden;
  $("formulas").hidden = !visible;
  $("vistas").classList.toggle("con-formulas", visible);
  $("ver-formulas").setAttribute("aria-expanded", String(visible));
  $("ver-formulas").textContent = visible ? "Ocultar fórmulas" : "Ver fórmulas";
  if (visible) mostrarFormulas();
});
$("mover-formulas").addEventListener("click", () => {
  const izquierda = $("vistas").classList.toggle("izquierda");
  $("mover-formulas").textContent = izquierda ? "→" : "←";
  $("mover-formulas").setAttribute("aria-label", izquierda ? "Mover fórmulas a la derecha" : "Mover fórmulas a la izquierda");
});

function actualizar() {
  const { n1, n2, angulo, modo, espejo } = estado;
  onda = calcular(n1, n2, angulo, modo, espejo);
  const limite = critico(n1, n2);
  const clave = [n1, n2, modo, espejo].join("|");
  if (clave !== claveCurva) {
    muestras = angulosCurva(n1, n2, espejo).map((x) => ({ x, r: calcular(n1, n2, x, modo, espejo).r }));
    claveCurva = clave;
  }
  $("n2").disabled = espejo;
  $("deslizador").value = angulo;
  $("deslizador").setAttribute("aria-valuetext", grados(angulo));
  $("r").textContent = porcentaje(onda.r);
  $("t").textContent = porcentaje(onda.t);
  $("angulo-t").textContent = onda.transmitido === null ? "—" : grados(onda.transmitido);
  $("medio1").textContent = "Medio 1 · n₁ = " + numero(n1);
  $("medio2").textContent = espejo ? "Espejo ideal" : "Medio 2 · n₂ = " + numero(n2);
  const reflejado = "Reflejado " + grados(angulo);
  const relacion = angulo < limite ? "incidencia inferior" : angulo > limite ? "incidencia superior" : "en el umbral";
  const umbral = limite === null ? "Crítico —" : "Crítico " + grados(limite, 5) + " (" + relacion + ")";
  $("angulos").textContent = espejo ? reflejado : [
    umbral, "Brewster (p) " + (n1 === n2 ? "—" : grados(brewster(n1, n2))), reflejado
  ].join(" · ");
  $("explicacion").textContent = espejo ? "El espejo ideal refleja toda la potencia incidente."
    : onda.total ? "Reflexión interna total. Hay un campo evanescente en el medio 2."
    : n1 === n2 ? "Índices iguales. Toda la potencia cruza la interfaz."
    : "R + T = 100 %. Los ángulos se miden desde la normal.";
  rayos.setAttribute("aria-label", "Incidencia y reflexión a " + grados(angulo)
    + (onda.transmitido === null ? ". Ausencia de un rayo transmitido." : ". Ángulo transmitido " + grados(onda.transmitido) + "."));
  dibujarRayos();
  dibujarCurvas();
  if (!$("formulas").hidden) mostrarFormulas();
}

function mostrarFormulas() {
  const { n1, n2, angulo, modo, espejo } = estado;
  const secciones = [];
  function seccion(titulo, ecuaciones, nota) {
    const bloque = document.createElement("section");
    bloque.className = "formula";
    const encabezado = document.createElement("h3");
    encabezado.textContent = titulo;
    bloque.append(encabezado);
    for (const texto of ecuaciones) {
      const linea = document.createElement("p");
      linea.className = "ecuacion";
      linea.textContent = texto;
      bloque.append(linea);
    }
    if (nota) {
      const linea = document.createElement("p");
      linea.textContent = nota;
      bloque.append(linea);
    }
    secciones.push(bloque);
  }

  const incidencia = grados(angulo);
  seccion("Ley de la reflexión", ["θᵣ = θᵢ = " + incidencia]);
  if (espejo) {
    seccion("Espejo ideal", ["R = 1, T = 0"], "El modelo representa un conductor perfecto.");
  } else {
    const seno = numero(onda.seno, onda.total ? 12 : 6);
    const snell = ["n₁ sen θᵢ = n₂ sen θₜ", "sen θₜ ≈ (" + numero(n1) + " / " + numero(n2)
      + ") · sen(" + incidencia + ") ≈ " + seno];
    if (onda.transmitido !== null) snell.push("θₜ ≈ " + grados(onda.transmitido));
    seccion("Ley de Snell", snell, onda.total ? "El seno supera 1. El ángulo transmitido carece de un valor real." : "");
    if (onda.total) {
      seccion("Reflexión interna total", ["θc = arcsen(n₂ / n₁) ≈ " + grados(critico(n1, n2), 5),
        "Rₛ = Rₚ = 1"], "El campo evanescente carece de flujo neto de potencia normal a la interfaz.");
    } else {
      const sustitucion = (a, b, amplitud) => "(" + numero(a, 6) + " − " + numero(b, 6) + ") / ("
        + numero(a, 6) + " + " + numero(b, 6) + ") ≈ " + numero(amplitud, 6);
      seccion("Ecuaciones de Fresnel", [
        "cᵢ = cos θᵢ ≈ " + numero(onda.ci, 6) + " · cₜ = cos θₜ ≈ " + numero(onda.ct, 6),
        "rₛ = (n₁cᵢ − n₂cₜ) / (n₁cᵢ + n₂cₜ)", sustitucion(n1 * onda.ci, n2 * onda.ct, onda.as),
        "rₚ = (n₂cᵢ − n₁cₜ) / (n₂cᵢ + n₁cₜ)", sustitucion(n2 * onda.ci, n1 * onda.ct, onda.ap),
        "Rₛ = rₛ² ≈ " + porcentaje(onda.rs, 3), "Rₚ = rₚ² ≈ " + porcentaje(onda.rp, 3),
        modo === "s" ? "R = Rₛ" : modo === "p" ? "R = Rₚ" : "Sin polarizar · R = (Rₛ + Rₚ) / 2"
      ]);
      if (n1 !== n2) seccion("Ángulo de Brewster", ["θB = arctan(n₂ / n₁) ≈ " + grados(brewster(n1, n2))],
        "En este ángulo, la potencia reflejada con polarización p es cero.");
    }
  }
  seccion("Balance de potencia", ["R ≈ " + porcentaje(onda.r, 3), "T = 1 − R ≈ " + porcentaje(onda.t, 3)]);
  $("pasos").replaceChildren(...secciones);
}

function lienzo(canvas) {
  const w = canvas.clientWidth;
  const h = canvas.clientHeight;
  if (!w || !h) return null;
  const escala = window.devicePixelRatio || 1;
  const pixelesX = Math.round(w * escala);
  const pixelesY = Math.round(h * escala);
  if (canvas.width !== pixelesX || canvas.height !== pixelesY) {
    canvas.width = pixelesX;
    canvas.height = pixelesY;
  }
  const g = canvas.getContext("2d");
  g.setTransform(pixelesX / w, 0, 0, pixelesY / h, 0, 0);
  g.clearRect(0, 0, w, h);
  g.font = "12px system-ui, sans-serif";
  return { g, w, h };
}

function linea(g, x1, y1, x2, y2, color, ancho = 1) {
  g.strokeStyle = color;
  g.lineWidth = ancho;
  g.beginPath();
  g.moveTo(x1, y1);
  g.lineTo(x2, y2);
  g.stroke();
}

function rayo(g, inicio, fin, color, potencia, indice, superpuesto = false) {
  const dx = fin.x - inicio.x;
  const dy = fin.y - inicio.y;
  const longitud = Math.hypot(dx, dy);
  const ux = dx / longitud;
  const uy = dy / longitud;
  const escala = Math.sqrt(potencia);
  const ancho = 1.2 + 2 * escala;
  if (superpuesto) g.setLineDash([5, 5]);
  linea(g, inicio.x, inicio.y, fin.x, fin.y, color, ancho);
  g.setLineDash([]);
  const x = inicio.x + dx * .72;
  const y = inicio.y + dy * .72;
  linea(g, x - ux * 8 - uy * 4, y - uy * 8 + ux * 4, x, y, color, ancho);
  linea(g, x - ux * 8 + uy * 4, y - uy * 8 - ux * 4, x, y, color, ancho);
  if (!$("animacion").checked) return;
  const paso = 32 / indice;
  const ala = 3 + 6 * escala;
  g.globalAlpha = .56;
  for (let d = paso * fase; d < longitud - 4; d += paso) {
    if (d < 6) continue;
    const px = inicio.x + ux * d;
    const py = inicio.y + uy * d;
    linea(g, px - uy * ala, py + ux * ala, px + uy * ala, py - ux * ala, color);
  }
  g.globalAlpha = 1;
}

function dibujarRayos() {
  const lienzoActual = lienzo(rayos);
  if (!lienzoActual || !onda) return;
  const { g, w, h } = lienzoActual;
  const origen = { x: w / 2, y: h / 2 };
  g.fillStyle = "#101d30";
  g.fillRect(0, 0, w, origen.y);
  g.fillStyle = estado.espejo ? "#303f50" : "#102c37";
  g.fillRect(0, origen.y, w, origen.y);
  g.save();
  g.beginPath();
  g.rect(0, 0, w, h);
  g.clip();
  for (let x = origen.x % 24; x < w; x += 24) linea(g, x, 0, x, h, "#ffffff13");
  for (let y = origen.y % 24; y < h; y += 24) linea(g, 0, y, w, y, "#ffffff13");
  if (estado.espejo) {
    g.save();
    g.beginPath();
    g.rect(0, origen.y, w, origen.y);
    g.clip();
    for (let x = 0; x < w + h; x += 13) linea(g, x, origen.y, x - h / 2, h, "#ffffff26");
    g.restore();
  }
  linea(g, 0, origen.y, w, origen.y, "#9bb3cd", estado.espejo ? 2 : 1);
  g.setLineDash([4, 5]);
  linea(g, origen.x, 6, origen.x, estado.espejo ? origen.y : h - 6, "#aabbcc");
  g.setLineDash([]);
  const distancia = Math.min(h * .41, w * .41);
  const extremo = (angulo, direccion) => ({
    x: origen.x + distancia * Math.sin(angulo * rad),
    y: origen.y + direccion * distancia * Math.cos(angulo * rad)
  });
  const incidencia = estado.angulo;
  rayo(g, extremo(-incidencia, -1), origen, colores.i, 1, estado.n1);
  if (onda.r > 1e-7) rayo(g, origen, extremo(incidencia, -1), colores.r, onda.r, estado.n1, incidencia < 1);
  if (onda.t > 1e-7 && onda.transmitido !== null) {
    rayo(g, origen, extremo(onda.transmitido, 1), colores.t, onda.t, estado.n2);
  }
  g.restore();
  g.fillStyle = colores.texto;
  g.fillText("Normal", origen.x + 7, 15);
  g.textAlign = "right";
  g.fillText("Interfaz", w - 8, origen.y - 7);
}

function areaCurva(w, h) {
  return { x: 39, y: 12, ancho: w - 54, alto: h - 40 };
}

function dibujarCurvas() {
  const lienzoActual = lienzo(curvas);
  if (!lienzoActual || !onda) return;
  const { g, w, h } = lienzoActual;
  const a = areaCurva(w, h);
  const x = (angulo) => a.x + angulo / 90 * a.ancho;
  const y = (valor) => a.y + (1 - valor) * a.alto;
  g.fillStyle = colores.texto;
  for (let i = 0; i <= 100; i += 25) {
    linea(g, a.x, y(i / 100), x(90), y(i / 100), colores.rejilla);
    g.textAlign = "right";
    g.fillText(i + "%", a.x - 5, y(i / 100) + 4);
  }
  const paso = a.ancho < 280 ? 30 : 15;
  for (let i = 0; i <= 90; i += paso) {
    linea(g, x(i), a.y, x(i), y(0), colores.rejilla);
    g.textAlign = "center";
    g.fillText(i + "°", x(i), y(0) + 17);
  }
  const punto = x(estado.angulo);
  g.setLineDash([4, 4]);
  linea(g, punto, a.y, punto, y(0), "#cad9eb");
  g.setLineDash([]);
  for (const reflejada of [true, false]) {
    const color = reflejada ? colores.r : colores.t;
    g.lineWidth = 2;
    g.strokeStyle = color;
    g.beginPath();
    for (const muestra of muestras) {
      g.lineTo(x(muestra.x), y(reflejada ? muestra.r : 1 - muestra.r));
    }
    g.stroke();
    g.fillStyle = color;
    g.beginPath();
    g.arc(punto, y(reflejada ? onda.r : onda.t), 4, 0, 2 * Math.PI);
    g.fill();
  }
}

curvas.addEventListener("click", (evento) => {
  const caja = curvas.getBoundingClientRect();
  const a = areaCurva(curvas.clientWidth, curvas.clientHeight);
  const x = evento.clientX - caja.left - a.x;
  const y = evento.clientY - caja.top - a.y;
  if (x >= 0 && x <= a.ancho && y >= 0 && y <= a.alto) elegirAngulo(90 * x / a.ancho);
});

function animar(tiempo) {
  if (ultimoTiempo !== undefined) fase = (fase + Math.min(50, tiempo - ultimoTiempo) / 711) % 1;
  ultimoTiempo = tiempo;
  dibujarRayos();
  fotograma = requestAnimationFrame(animar);
}

function configurarAnimacion() {
  cancelAnimationFrame(fotograma);
  ultimoTiempo = undefined;
  if ($("animacion").checked && !document.hidden) fotograma = requestAnimationFrame(animar);
  else dibujarRayos();
}

$("animacion").checked = !movimiento.matches;
$("animacion").addEventListener("change", configurarAnimacion);
movimiento.addEventListener("change", (e) => {
  $("animacion").checked = !e.matches;
  configurarAnimacion();
});
document.addEventListener("visibilitychange", configurarAnimacion);
aplicarEjemplo(1);
const redibujar = new ResizeObserver(() => {
  dibujarRayos();
  dibujarCurvas();
});
redibujar.observe(rayos);
redibujar.observe(curvas);
configurarAnimacion();
