import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';

export default function LowStock() {
  const { data, isLoading, isError } = useQuery({ queryKey: ['low-stock'], queryFn: async () => (await api.get('/products/low-stock')).data });
  const items = data || [];

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">Low Stock</h2>
        <Link to="/inventory" className="text-sm underline">Back to inventory</Link>
      </div>
      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Product</th><th className="text-left p-3">SKU</th><th className="text-left p-3">Stock</th><th className="text-left p-3">Minimum</th><th className="p-3"></th></tr></thead>
          <tbody>
            {items.map(p => (
              <tr key={p.id} className="border-t">
                <td className="p-3">{p.name}</td>
                <td className="p-3">{p.sku || '-'}</td>
                <td className="p-3 text-red-600 font-semibold">{p.stockQuantity}</td>
                <td className="p-3">{p.minStock}</td>
                <td className="p-3"><Link className="text-[#2E7D32] underline" to={`/products/${p.id}`}>Open</Link></td>
              </tr>
            ))}
          </tbody>
        </table>
        {isLoading && <div className="p-6 text-center text-gray-500">Loading low stock products...</div>}
        {isError && <div className="p-6 text-center text-red-600">Could not load low stock products.</div>}
        {!isLoading && !isError && items.length === 0 && <div className="p-6 text-center text-gray-500">All products are above their minimum stock level.</div>}
      </CardContent></Card>
    </div>
  );
}