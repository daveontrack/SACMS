import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';

const money = (v) => `${Number(v ?? 0).toLocaleString('en-ET', { minimumFractionDigits: 2 })} ETB`;

export default function InventoryValuation() {
  const valuation = useQuery({ queryKey: ['inventory-valuation'], queryFn: async () => (await api.get('/reports/inventory/valuation')).data });
  const products = useQuery({ queryKey: ['products-valuation'], queryFn: async () => (await api.get('/products', { params: { pageSize: 200 } })).data });
  const items = (products.data?.items || []).map(p => ({ ...p, value: Number(p.stockQuantity) * Number(p.purchasePrice) }));

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">Inventory Valuation</h2>
        <Link to="/inventory" className="text-sm underline">Back to inventory</Link>
      </div>

      <Card><CardContent>
        <div className="text-xs text-gray-500">Total inventory value (at purchase price)</div>
        <div className="text-3xl font-bold text-[#173D2A]">{money(valuation.data?.total)}</div>
      </CardContent></Card>

      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr>
            <th className="text-left p-3">Product</th><th className="text-left p-3">Stock</th><th className="text-left p-3">Purchase price</th><th className="text-left p-3">Value</th>
          </tr></thead>
          <tbody>
            {items.map(p => (
              <tr key={p.id} className="border-t">
                <td className="p-3">{p.name}</td>
                <td className="p-3">{p.stockQuantity}</td>
                <td className="p-3">{money(p.purchasePrice)}</td>
                <td className="p-3">{money(p.value)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {products.isLoading && <div className="p-6 text-center text-gray-500">Loading products...</div>}
        {products.isError && <div className="p-6 text-center text-red-600">Could not load product valuation.</div>}
        {!products.isLoading && !products.isError && items.length === 0 && <div className="p-6 text-center text-gray-500">No products to value.</div>}
      </CardContent></Card>
    </div>
  );
}