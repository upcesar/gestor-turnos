"""Genera el PDF de un documento Markdown (con diagramas Mermaid) usando Microsoft Edge sin interfaz.

Uso: python scripts/generar_pdf.py <documento.md>
Requiere conexión a Internet para cargar marked y mermaid.
"""
import html
import json
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path
from typing import Optional

PLANTILLA = """<!DOCTYPE html>
<html lang="es">
<head>
<meta charset="utf-8">
<title>__TITULO__</title>
<style>
  body { font-family: "Segoe UI", sans-serif; font-size: 11pt; line-height: 1.45; margin: 0; }
  table { border-collapse: collapse; width: 100%; }
  th, td { border: 1px solid #bbb; padding: 4px 8px; text-align: left; vertical-align: top; }
  pre { background: #f5f5f5; padding: 8px; white-space: pre-wrap; }
  blockquote { border-left: 4px solid #d98c00; margin-left: 0; padding-left: 10px; }
  del { color: #a00; }
  .mermaid { background: none; text-align: center; page-break-inside: avoid; }
  .mermaid svg { max-width: 100%; }
  @page { size: A4; margin: 18mm; }
</style>
<script src="https://cdn.jsdelivr.net/npm/marked@12/marked.min.js"></script>
<script src="https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.min.js"></script>
</head>
<body>
<main id="contenido"></main>
<script id="fuente" type="application/json">__FUENTE__</script>
<script>
  const contenido = document.getElementById("contenido");
  contenido.innerHTML = marked.parse(JSON.parse(document.getElementById("fuente").textContent));
  contenido.querySelectorAll("code.language-mermaid").forEach((codigo) => {
    const diagrama = document.createElement("div");
    diagrama.className = "mermaid";
    diagrama.textContent = codigo.textContent;
    codigo.parentElement.replaceWith(diagrama);
  });
  mermaid.initialize({ startOnLoad: false });
  mermaid.run().then(() => document.body.setAttribute("data-listo", "si"));
</script>
</body>
</html>
"""


def construir_html(markdown: str, titulo: str) -> str:
    fuente = json.dumps(markdown, ensure_ascii=False).replace("</", "<\\/")
    return PLANTILLA.replace("__TITULO__", html.escape(titulo)).replace("__FUENTE__", fuente)


def _buscar_edge() -> Optional[str]:
    candidatos = [
        os.environ.get("EDGE_PATH"),
        shutil.which("msedge"),
        r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
        r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
    ]
    return next((c for c in candidatos if c and Path(c).is_file()), None)


def _ejecutar_edge(edge: str, perfil: str, pagina: Path, *opciones: str) -> str:
    orden = [edge, "--headless=new", "--disable-gpu", f"--user-data-dir={perfil}",
             "--virtual-time-budget=20000", *opciones, pagina.as_uri()]
    return subprocess.run(orden, capture_output=True, encoding="utf-8", errors="replace",
                          timeout=120).stdout or ""


def main(argumentos: list[str]) -> int:
    if len(argumentos) != 1 or not Path(argumentos[0]).is_file():
        print("Uso: python scripts/generar_pdf.py <documento.md existente>", file=sys.stderr)
        return 2
    origen = Path(argumentos[0]).resolve()
    destino = origen.with_suffix(".pdf")
    edge = _buscar_edge()
    if edge is None:
        print("No se encontró Microsoft Edge; define EDGE_PATH.", file=sys.stderr)
        return 1

    carpeta = tempfile.mkdtemp()
    try:
        pagina = Path(carpeta) / "documento.html"
        pagina.write_text(construir_html(origen.read_text(encoding="utf-8"), origen.stem),
                          encoding="utf-8")
        perfil = str(Path(carpeta) / "perfil")
        if 'data-listo="si"' not in _ejecutar_edge(edge, perfil, pagina, "--dump-dom"):
            print("La página no terminó de dibujarse (¿sin Internet o un diagrama con errores?).",
                  file=sys.stderr)
            return 1
        temporal = Path(carpeta) / "documento.pdf"
        _ejecutar_edge(edge, perfil, pagina, f"--print-to-pdf={temporal}", "--no-pdf-header-footer")
        if not temporal.is_file() or temporal.stat().st_size == 0:
            print("Edge no generó el PDF.", file=sys.stderr)
            return 1
        shutil.move(temporal, destino)
    finally:
        shutil.rmtree(carpeta, ignore_errors=True)
    print(destino)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
