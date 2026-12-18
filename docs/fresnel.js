"use strict";

const Fresnel = (() => {
  const rad = Math.PI / 180;

  function critico(n1, n2) {
    return n1 > n2 ? Math.asin(n2 / n1) / rad : null;
  }

  function brewster(n1, n2) {
    return Math.atan(n2 / n1) / rad;
  }

  function calcular(n1, n2, angulo, polarizacion, espejo = false) {
    if (espejo) return { r: 1, t: 0, rs: 1, rp: 1, transmitido: null, total: false };
    const limite = critico(n1, n2);
    const seno = n1 / n2 * Math.sin(angulo * rad);
    const ci = Math.cos(angulo * rad);
    if (limite !== null && angulo > limite) {
      return { r: 1, t: 0, rs: 1, rp: 1, transmitido: null, total: true, seno, ci };
    }
    const st = angulo === limite ? 1 : Math.min(1, seno);
    const ct = n1 === n2 ? ci : Math.sqrt(1 - st * st);
    const as = n1 === n2 ? 0 : (n1 * ci - n2 * ct) / (n1 * ci + n2 * ct);
    const ap = n1 === n2 ? 0 : (n2 * ci - n1 * ct) / (n2 * ci + n1 * ct);
    const rs = as * as;
    const rp = ap * ap;
    const r = polarizacion === "s" ? rs : polarizacion === "p" ? rp : (rs + rp) / 2;
    return { r, t: 1 - r, rs, rp, as, ap, seno: st, ci, ct, total: false,
      transmitido: n1 === n2 ? angulo : Math.asin(st) / rad };
  }

  function angulosCurva(n1, n2, espejo) {
    const angulos = new Set(Array.from({ length: 901 }, (_, i) => i / 10));
    const limite = espejo ? null : critico(n1, n2);
    if (limite !== null) {
      angulos.add(limite);
      for (let i = 1; i <= 120; i++) angulos.add(limite - i * i / 120000);
    }
    return Array.from(angulos).sort((a, b) => a - b);
  }

  return { rad, critico, brewster, calcular, angulosCurva };
})();
