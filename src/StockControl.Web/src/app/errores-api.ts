export interface ErrorCampo {
  campo: string;
  mensaje: string;
}

export function erroresDe(err: { error?: unknown } | null | undefined): ErrorCampo[] {
  const cuerpo = err?.error;
  if (cuerpo && typeof cuerpo === 'object' && Array.isArray((cuerpo as { errores?: unknown }).errores)) {
    return ((cuerpo as { errores: ErrorCampo[] }).errores)
      .filter((e) => e && typeof e.mensaje === 'string')
      .map((e) => ({ campo: e.campo ?? '', mensaje: e.mensaje }));
  }
  if (typeof cuerpo === 'string' && cuerpo) return [{ campo: '', mensaje: cuerpo }];
  return [];
}

export function mensajeError(err: { error?: unknown } | null | undefined, fallback: string): string {
  const lista = erroresDe(err);
  if (lista.length) return lista.map((e) => e.mensaje).join(' ');
  return fallback;
}

export function mapaErrores(err: { error?: unknown } | null | undefined): Record<string, string> {
  const mapa: Record<string, string> = {};
  for (const e of erroresDe(err)) {
    if (e.campo) mapa[e.campo] = e.mensaje;
  }
  return mapa;
}

export function errorGeneral(err: { error?: unknown } | null | undefined, fallback: string): string {
  const lista = erroresDe(err);
  const sinCampo = lista.filter((e) => !e.campo);
  if (sinCampo.length) return sinCampo.map((e) => e.mensaje).join(' ');
  if (lista.some((e) => e.campo)) return '';
  return fallback;
}

export function errorRestante(err: { error?: unknown } | null | undefined, fallback: string, mostrados: string[]): string {
  const lista = erroresDe(err);
  const resto = lista.filter((e) => !e.campo || !mostrados.includes(e.campo));
  if (resto.length) return resto.map((e) => e.mensaje).join(' ');
  if (lista.length) return '';
  return fallback;
}
