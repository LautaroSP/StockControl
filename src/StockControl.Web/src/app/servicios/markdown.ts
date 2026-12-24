export interface EntradaIndice {
  id: string;
  texto: string;
  nivel: 2 | 3;
}

export interface ResultadoMarkdown {
  html: string;
  indice: EntradaIndice[];
}

export function renderizarMarkdown(md: string): ResultadoMarkdown {
  const lineas = md.replace(/\r\n?/g, '\n').split('\n');
  const salida: string[] = [];
  const indice: EntradaIndice[] = [];
  const idsUsados = new Map<string, number>();

  let i = 0;
  while (i < lineas.length) {
    const linea = lineas[i];

    if (/^\s*$/.test(linea)) {
      i++;
      continue;
    }

    if (/^```/.test(linea.trim())) {
      const bloque: string[] = [];
      i++;
      while (i < lineas.length && !/^```/.test(lineas[i].trim())) {
        bloque.push(escaparHtml(lineas[i]));
        i++;
      }
      if (i < lineas.length) i++;
      salida.push(`<pre><code>${bloque.join('\n')}</code></pre>`);
      continue;
    }

    if (/^\s*([-*_])\1{2,}\s*$/.test(linea)) {
      salida.push('<hr>');
      i++;
      continue;
    }

    const enc = /^(#{1,4})\s+(.+?)\s*$/.exec(linea);
    if (enc) {
      const nivel = enc[1].length;
      const texto = enc[2];
      const id = generarId(texto, idsUsados);
      if (nivel === 2 || nivel === 3) {
        indice.push({ id, texto: quitarFormato(texto), nivel });
      }
      salida.push(`<h${nivel} id="${id}">${formatearInline(texto)}</h${nivel}>`);
      i++;
      continue;
    }

    if (/^>\s?/.test(linea)) {
      const cita: string[] = [];
      while (i < lineas.length && /^>\s?/.test(lineas[i])) {
        cita.push(formatearInline(lineas[i].replace(/^>\s?/, '')));
        i++;
      }
      salida.push(`<blockquote><p>${cita.join('<br>')}</p></blockquote>`);
      continue;
    }

    if (esFilaTabla(linea) && i + 1 < lineas.length && esSeparadorTabla(lineas[i + 1])) {
      const headers = partirCeldas(linea);
      i += 2;
      const filas: string[][] = [];
      while (i < lineas.length && esFilaTabla(lineas[i])) {
        filas.push(partirCeldas(lineas[i]));
        i++;
      }
      const ths = headers.map((h) => `<th>${formatearInline(h)}</th>`).join('');
      const trs = filas
        .map((f) => `<tr>${f.map((c) => `<td>${formatearInline(c)}</td>`).join('')}</tr>`)
        .join('');
      salida.push(`<div class="manual-tabla"><table><thead><tr>${ths}</tr></thead><tbody>${trs}</tbody></table></div>`);
      continue;
    }

    if (/^\s*[-*]\s+/.test(linea)) {
      const items: string[] = [];
      while (i < lineas.length && /^\s*[-*]\s+/.test(lineas[i])) {
        items.push(`<li>${formatearInline(lineas[i].replace(/^\s*[-*]\s+/, ''))}</li>`);
        i++;
      }
      salida.push(`<ul>${items.join('')}</ul>`);
      continue;
    }

    if (/^\s*\d+\.\s+/.test(linea)) {
      const items: string[] = [];
      while (i < lineas.length && /^\s*\d+\.\s+/.test(lineas[i])) {
        items.push(`<li>${formatearInline(lineas[i].replace(/^\s*\d+\.\s+/, ''))}</li>`);
        i++;
      }
      salida.push(`<ol>${items.join('')}</ol>`);
      continue;
    }

    const parrafo: string[] = [];
    while (
      i < lineas.length &&
      !/^\s*$/.test(lineas[i]) &&
      !/^(#{1,4})\s+/.test(lineas[i]) &&
      !/^```/.test(lineas[i].trim()) &&
      !/^\s*([-*_])\1{2,}\s*$/.test(lineas[i]) &&
      !/^>\s?/.test(lineas[i]) &&
      !/^\s*[-*]\s+/.test(lineas[i]) &&
      !/^\s*\d+\.\s+/.test(lineas[i]) &&
      !(esFilaTabla(lineas[i]) && i + 1 < lineas.length && esSeparadorTabla(lineas[i + 1]))
    ) {
      parrafo.push(formatearInline(lineas[i].trim()));
      i++;
    }
    salida.push(`<p>${parrafo.join(' ')}</p>`);
  }

  return { html: salida.join('\n'), indice };
}

function esFilaTabla(linea: string): boolean {
  const t = linea.trim();
  return t.startsWith('|') && t.endsWith('|') && t.length > 2;
}

function esSeparadorTabla(linea: string): boolean {
  return /^\s*\|(?:\s*:?-+:?\s*\|)+\s*$/.test(linea);
}

function partirCeldas(linea: string): string[] {
  return linea.trim().slice(1, -1).split('|').map((c) => c.trim());
}

function generarId(texto: string, usados: Map<string, number>): string {
  const base = quitarFormato(texto)
    .toLowerCase()
    .replace(/[^\p{L}\p{N}\s-]/gu, '')
    .trim()
    .replace(/\s+/g, '-');
  const cuenta = usados.get(base) ?? 0;
  usados.set(base, cuenta + 1);
  return cuenta === 0 ? base : `${base}-${cuenta}`;
}

function quitarFormato(texto: string): string {
  return texto
    .replace(/`([^`]+)`/g, '$1')
    .replace(/\*\*([^*]+)\*\*/g, '$1')
    .replace(/\*([^*]+)\*/g, '$1')
    .replace(/\[([^\]]+)\]\([^)]+\)/g, '$1');
}

function escaparHtml(texto: string): string {
  return texto
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function formatearInline(texto: string): string {
  const codigos: string[] = [];
  let t = escaparHtml(texto).replace(/`([^`]+)`/g, (_, c: string) => {
    const idx = codigos.push(`<code>${c}</code>`) - 1;
    return `\u0000CODE${idx}\u0000`;
  });

  t = t.replace(/\[([^\]]+)\]\(([^)]+)\)/g, (_, label: string, url: string) => {
    const segura = /^(https?:\/\/|\/|#)/.test(url) ? url : '#';
    const extra = segura.startsWith('http') ? ' target="_blank" rel="noopener"' : '';
    return `<a href="${segura}"${extra}>${label}</a>`;
  });

  t = t.replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>');
  t = t.replace(/\*([^*]+)\*/g, '<em>$1</em>');

  return t.replace(/\u0000CODE(\d+)\u0000/g, (_, idx: string) => codigos[Number(idx)]);
}
