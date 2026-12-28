// Reads the logs back. Only answers on the deployment's own address, which Vercel keeps behind the team's sign-in;
// on the open address the game uses, it says no.
//   /api/read                          every letter, newest first
//   /api/read?day=2026-12-27&phone=iPhone17,1-0a1b2c3d     that phone's lines, in order
import { get, list } from '@vercel/blob';

export async function GET(request) {
  if (!process.env.VERCEL_URL || request.headers.get('host') !== process.env.VERCEL_URL) return new Response('no', { status: 404 });
  const q = new URL(request.url).searchParams, day = q.get('day'), phone = q.get('phone');
  const all = [];
  for (let cursor; ;) {
    const page = await list({ prefix: day ? `${day}/` : '', cursor, limit: 1000 });
    all.push(...page.blobs);
    if (!page.hasMore) break;
    cursor = page.cursor;
  }
  all.sort((a, b) => a.pathname < b.pathname ? -1 : 1);
  if (!day) return new Response(all.reverse().map(b => `${b.pathname}  ${b.size}`).join('\n') || 'nothing yet');
  const parts = [];
  for (const b of all) {
    if (phone && !b.pathname.includes(`_${phone}_`)) continue;
    const one = await get(b.pathname, { access: 'private' });
    parts.push(`##### ${b.pathname}\n${await new Response(one.stream).text()}`);
  }
  return new Response(parts.join('\n') || 'nothing that day');
}
