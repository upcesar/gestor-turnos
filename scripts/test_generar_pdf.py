import json
import os
import re
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

import generar_pdf


def markdown_incrustado(html: str) -> str:
    datos = re.search(r'<script id="fuente" type="application/json">(.*?)</script>', html, re.S)
    return json.loads(datos.group(1))


class ConstruirHtmlTests(unittest.TestCase):
    def test_conserva_el_texto_del_plan_con_acentos_y_tachados(self):
        # Arrange
        markdown = "# Diseño\n\n~~Antes~~\n\n> **Nota de revisión:** después"

        # Act
        html = generar_pdf.construir_html(markdown, "Plan")

        # Assert
        self.assertIn('<meta charset="utf-8">', html)
        self.assertEqual(markdown_incrustado(html), markdown)

    def test_un_cierre_de_script_en_el_plan_no_rompe_la_pagina(self):
        # Arrange
        markdown = "Texto con </script><b>etiquetas</b>"

        # Act
        html = generar_pdf.construir_html(markdown, "Plan")

        # Assert
        self.assertNotIn("</script><b>", html)
        self.assertEqual(markdown_incrustado(html), markdown)

    def test_el_titulo_se_escapa(self):
        # Arrange
        titulo = "A <B>"

        # Act
        html = generar_pdf.construir_html("x", titulo)

        # Assert
        self.assertIn("<title>A &lt;B&gt;</title>", html)


class MainTests(unittest.TestCase):
    def test_falla_si_el_plan_no_existe(self):
        # Arrange
        with tempfile.TemporaryDirectory() as carpeta:
            ausente = Path(carpeta) / "no-existe.md"

            # Act
            codigo = generar_pdf.main([str(ausente)])

            # Assert
            self.assertNotEqual(codigo, 0)
            self.assertFalse(ausente.with_suffix(".pdf").exists())

    def test_falla_sin_dejar_pdf_si_la_pagina_no_se_dibuja(self):
        # Arrange: un "navegador" que no dibuja nada
        with tempfile.TemporaryDirectory() as carpeta:
            plan = Path(carpeta) / "plan.md"
            plan.write_text("# Plan", encoding="utf-8")

            # Act
            with mock.patch.dict(os.environ, {"EDGE_PATH": sys.executable}):
                codigo = generar_pdf.main([str(plan)])

            # Assert
            self.assertEqual(codigo, 1)
            self.assertFalse(plan.with_suffix(".pdf").exists())


if __name__ == "__main__":
    unittest.main()
