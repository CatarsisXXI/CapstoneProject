// SBI-PE · gráficos con Chart.js 4 a partir de atributos data-* del lienzo:
//   data-grafico="barras-h | barras | dona", data-etiquetas='["A","B"]', data-valores='[1,2]',
//   data-colores='["#0B6E5F"]' (opcional), data-formato="soles | cantidad", data-enteros (eje solo con enteros, para conteos).
(function () {
  "use strict";
  if (!window.Chart) {
    return;
  }

  var formato = new Intl.NumberFormat("es-PE", { maximumFractionDigits: 2 });
  var soles = new Intl.NumberFormat("es-PE", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  var compacto = new Intl.NumberFormat("es-PE", { notation: "compact", maximumFractionDigits: 1 });
  Chart.defaults.font.family = "Plex, 'Segoe UI', sans-serif";
  Chart.defaults.color = "#4E6962";

  function texto(valor, tipo) {
    return tipo === "soles" ? "S/ " + soles.format(valor) : formato.format(valor);
  }

  document.querySelectorAll("canvas[data-grafico]").forEach(function (lienzo) {
    var tipo = lienzo.getAttribute("data-grafico");
    var etiquetas = JSON.parse(lienzo.getAttribute("data-etiquetas") || "[]");
    var valores = JSON.parse(lienzo.getAttribute("data-valores") || "[]");
    var colores = JSON.parse(lienzo.getAttribute("data-colores") || "[\"#0B6E5F\"]");
    var tipoValor = lienzo.getAttribute("data-formato") || "cantidad";
    var horizontal = tipo === "barras-h";

    var configuracion = {
      type: tipo === "dona" ? "doughnut" : "bar",
      data: {
        labels: etiquetas,
        datasets: [{
          data: valores,
          backgroundColor: colores.length === 1 ? colores[0] : colores,
          borderRadius: tipo === "dona" ? 0 : 3,
          maxBarThickness: 22
        }]
      },
      options: {
        indexAxis: horizontal ? "y" : "x",
        maintainAspectRatio: false,
        animation: false,
        plugins: {
          legend: { display: tipo === "dona", position: "bottom" },
          tooltip: { callbacks: { label: function (c) { return " " + texto(tipo === "dona" ? c.parsed : (horizontal ? c.parsed.x : c.parsed.y), tipoValor); } } }
        }
      }
    };

    if (tipo !== "dona") {
      var ejeValor = { grid: { color: "#E7EDEB" }, beginAtZero: true, ticks: { callback: function (v) { return (tipoValor === "soles" ? "S/ " : "") + compacto.format(v); } } };
      if (lienzo.hasAttribute("data-enteros")) {
        ejeValor.ticks.precision = 0;
      }
      var ejeEtiqueta = { grid: { display: false } };
      configuracion.options.scales = horizontal ? { x: ejeValor, y: ejeEtiqueta } : { x: ejeEtiqueta, y: ejeValor };
    }

    new Chart(lienzo, configuracion);
  });
})();
