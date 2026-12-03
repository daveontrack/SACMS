export function Card({ children, className = '' }) {
  return <div className={`bg-white rounded-lg shadow-sm border ${className}`}>{children}</div>;
}
export function CardHeader({ children, className = '' }) {
  return <div className={`px-4 py-3 border-b ${className}`}>{children}</div>;
}
export function CardTitle({ children, className = '' }) {
  return <h3 className={`font-semibold text-[#173D2A] ${className}`}>{children}</h3>;
}
export function CardContent({ children, className = '' }) {
  return <div className={`p-4 ${className}`}>{children}</div>;
}
