// The game sends new lines of its speed log here (Visual/PerfMail.cs). They go in a private store and delete
// themselves after 60 days. Nothing can be read back through this address; reading is api/read.js.
import { list, put } from '@vercel/blob';

const MOST = 260_000;     // bytes in one letter
const FULL = 900;         // letters a day, so nobody can fill the store

export async function POST(request) {
  const q = new URL(request.url).searchParams;
  const build = q.get('build') ?? '', phone = q.get('phone') ?? '', from = q.get('from') ?? '';
  if (!/^\d{1,5}$/.test(build) || !/^[A-Za-z0-9,]{1,24}-[0-9a-f]{8}$/.test(phone) || !/^\d{1,9}$/.test(from)) return new Response('no', { status: 400 });
  if (Number(request.headers.get('content-length') ?? 0) > MOST) return new Response('too long', { status: 413 });
  const text = await request.text();
  if (!text || Buffer.byteLength(text) > MOST) return new Response('too long', { status: 413 });

  const now = new Date().toISOString(), day = now.slice(0, 10);
  const { blobs } = await list({ prefix: `${day}/`, limit: 1000 });
  if (blobs.length >= FULL) return new Response('full', { status: 429 });
  await put(`${day}/${now.slice(11, 19).replaceAll(':', '')}_${phone}_b${build}_${from}.txt`, text, {
    access: 'private', contentType: 'text/plain; charset=utf-8', ttlDays: 60, addRandomSuffix: true,
  });
  return new Response('ok');
}
