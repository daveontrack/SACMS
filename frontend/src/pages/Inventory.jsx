import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Inventory() {
  const qc = useQueryClient();
  const [productId, setProductId] = useState('');
  const [quantity, setQuantity] = useState('');
  const [notes, setNotes] = useState('');

  const { data: txs } = useQuery({ queryKey: ['inv-txs'], queryFn: async () => (await api.get('/inventory/transactions', { params: { pageSize: 50 } })).data });
  const { data: products } = useQuery({ queryKey: ['products-all'], queryFn: async () => (await api.get('/products', { params: { pageSize: 200 } })).data });

  const adjust = useMutation({
    mutationFn: (d) => api.post('/inventory/adjustments', d),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['inv-txs'] }); setQuantity(''); setNotes(''); },
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });

  const items = txs?.items || [];
  const productList = products?.items || [];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="text-2xl font-bold text-[#173D2A]">Inventory</h2>
        <div className="flex gap-3 text-sm">
          <Link to="/inventory/low-stock" className="text-[#2E7D32] underline">Low stock</Link>
          <Link to="/inventory/transactions" className="text-[#2E7D32] underline">Transactions</Link>
          <Link to="/inventory/valuation" className="text-[#2E7D32] underline">Valuation</Link>
        </div>
      </div>
      <Card><CardContent>
        <h3 className="font-semibold mb-2">Stock Adjustment</h3>
        <div className="grid grid-cols-1 md:grid-cols-4 gap-3">
          <select value={productId} onChange={e => setProductId(e.target.value)} className="border rounded px-3 py-2">
            <option value="">Select product</option>
            {productList.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
          <input type="number" placeholder="Quantity (+/-)" value={quantity} onChange={e => setQuantity(e.target.value)} className="border rounded px-3 py-2" />
          <input placeholder="Notes" value={notes} onChange={e => setNotes(e.target.value)} className="border rounded px-3 py-2" />
          <Button onClick={() => adjust.mutate({ productId, quantity: Number(quantity), notes })} disabled={!productId || !quantity}>Adjust</Button>
        </div>
      </CardContent></Card>
      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Product</th><th className="text-left p-3">Type</th><th className="text-left p-3">Qty</th><th className="text-left p-3">Balance</th><th className="text-left p-3">Date</th></tr></thead>
          <tbody>{items.map(t => (
            <tr key={t.id} className="border-t">
              <td className="p-3">{t.productName}</td><td className="p-3">{t.type}</td><td className="p-3">{t.quantity}</td><td className="p-3">{t.balanceAfter}</td><td className="p-3">{new Date(t.transactionDate).toLocaleString()}</td>
            </tr>
          ))}</tbody>
        </table>
      </CardContent></Card>
    </div>
  );
}
