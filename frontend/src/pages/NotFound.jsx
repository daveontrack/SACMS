import { Link } from 'react-router-dom';

export default function NotFound() {
  return (
    <div className="min-h-[60vh] flex flex-col items-center justify-center text-center p-6">
      <h1 className="text-5xl font-bold text-[#173D2A]">404</h1>
      <p className="mt-3 text-gray-600">The page you are looking for does not exist.</p>
      <Link to="/" className="mt-6 rounded bg-[#173D2A] px-4 py-2 text-white">Back to dashboard</Link>
    </div>
  );
}