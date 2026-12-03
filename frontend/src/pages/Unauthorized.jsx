import { Link } from 'react-router-dom';

export default function Unauthorized() {
  return (
    <div className="min-h-[60vh] flex flex-col items-center justify-center text-center p-6">
      <h1 className="text-3xl font-bold text-[#173D2A]">Access denied</h1>
      <p className="mt-3 text-gray-600">Your role does not have permission to view this page.</p>
      <Link to="/" className="mt-6 rounded bg-[#173D2A] px-4 py-2 text-white">Back to dashboard</Link>
    </div>
  );
}