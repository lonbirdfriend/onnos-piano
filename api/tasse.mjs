// Vercel findet Funktionen nur hier oben. Gearbeitet wird in netz/api
import f from '../netz/api/tasse.mjs';
export const config = { runtime: 'nodejs', maxDuration: 10, regions: ['fra1'] };
export default f;
