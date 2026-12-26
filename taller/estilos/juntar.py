"""Mete los .js dentro de index.html y deja la página en un solo archivo: python juntar.py salida.html"""
import pathlib, sys
aqui = pathlib.Path(__file__).parent
html = (aqui / 'index.html').read_text('utf-8')
for js in ('estilos.js', 'cursores.js', 'apagar.js'):
    etiqueta = f'<script src="{js}"></script>'
    assert etiqueta in html, js
    html = html.replace(etiqueta, '<script>\n' + (aqui / js).read_text('utf-8') + '</script>')
pathlib.Path(sys.argv[1]).write_text(html, 'utf-8', newline='\n')
