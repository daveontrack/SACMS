import { Link, useSearchParams } from 'react-router-dom';

export default function Unauthorized() {
  const [params] = useSearchParams();
  const message = params.get('m');
  return (
    <div className="min-h-[60vh] flex flex-col items-center justify-center text-center p-6">
      <h1 className="text-3xl font-bold text-[#173D2A]">Access denied</h1>
      <p className="mt-3 text-gray-600 max-w-lg">
        {message || 'Your role does not have permission to view this page.'}
      </p>
      <div className="mt-6 flex gap-3">
        <Link to="/" className="rounded bg-[#173D2A] px-4 py-2 text-white">Back to dashboard</Link>
        <button onClick={() => window.history.back()} className="rounded border px-4 py-2">Go back</button>
      </div>
    </div>
  );
}