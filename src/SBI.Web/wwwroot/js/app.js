// SBI-PE · comportamiento común. Sin scripts en línea (CSP script-src 'self').
(function () {
  "use strict";

  // Anchos proporcionales (barras de estado y medidores): data-ancho="35.5".
  document.querySelectorAll("[data-ancho]").forEach(function (elemento) {
    var ancho = parseFloat(elemento.getAttribute("data-ancho"));
    if (!isNaN(ancho)) {
      elemento.style.width = Math.max(0, Math.min(100, ancho)) + "%";
    }
  });

  // Confirmación antes de acciones irreversibles: <form data-confirmar="¿Seguro?">.
  document.querySelectorAll("form[data-confirmar]").forEach(function (formulario) {
    formulario.addEventListener("submit", function (evento) {
      if (!window.confirm(formulario.getAttribute("data-confirmar"))) {
        evento.preventDefault();
      }
    });
  });

  // Confirmación de un botón concreto del formulario: <button data-confirmar="¿Seguro?">.
  document.querySelectorAll("button[data-confirmar]").forEach(function (boton) {
    boton.addEventListener("click", function (evento) {
      if (!window.confirm(boton.getAttribute("data-confirmar"))) {
        evento.preventDefault();
      }
    });
  });

  // Procesos largos (sincronización, importación): evita doble envío y avisa que se está procesando.
  document.querySelectorAll("form[data-procesando]").forEach(function (formulario) {
    formulario.addEventListener("submit", function () {
      formulario.querySelectorAll("button[type=submit]").forEach(function (boton) {
        boton.disabled = true;
        boton.textContent = formulario.getAttribute("data-procesando");
      });
    });
  });

  // Versión imprimible del reporte (HU12 CA2): <button data-imprimir>. El navegador ofrece «Guardar como PDF».
  document.querySelectorAll("[data-imprimir]").forEach(function (boton) {
    boton.addEventListener("click", function () {
      window.print();
    });
  });

  // Filtros que se aplican al cambiar la lista: <select data-autoenvio>.
  document.querySelectorAll("select[data-autoenvio]").forEach(function (lista) {
    lista.addEventListener("change", function () {
      if (lista.form) {
        lista.form.submit();
      }
    });
  });
})();
