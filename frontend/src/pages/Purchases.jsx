import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Purchases() {
  const qc = useQueryClient();
  const { data: purchases } = useQuery({ queryKey: ['purchases'], queryFn: async () => (await api.get('/purchases', { params: { pageSize: 50 } })).data });
  const { data: suppliers } = useQuery({ queryKey: ['suppliers-all'], queryFn: async () => (await api.get('/suppliers', { params: { pageSize: 200 } })).data });
  const { data: products } = useQuery({ queryKey: ['products-all2'], queryFn: async () => (await api.get('/products', { params: { pageSize: 200 } })).data });

  const [supplierId, setSupplierId] = useState('');
  const [items, setItems] = useState([]);
  const [prodId, setProdId] = useState('');
  const [qty, setQty] = useState('');
  const [price, setPrice] = useState('');
  const [receivePurchase, setReceivePurchase] = useState(null);
  const [receiveQtys, setReceiveQtys] = useState({});

  const create = useMutation({
    mutationFn: (d) => api.post('/purchases', d),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['purchases'] }); setItems([]); },
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });
  const approve = useMutation({
    mutationFn: (id) => api.post(`/purchases/${id}/approve`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['purchases'] }),
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });
  const cancel = useMutation({
    mutationFn: (id) => api.post(`/purchases/${id}/cancel`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['purchases'] }),
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });
  const receiveAll = useMutation({
    mutationFn: (p) => api.post('/purchases/' + p.id + '/receive', { purchaseId: p.id, items: p.items.filter(i => i.receivedQuantity < i.quantity).map(i => ({ purchaseItemId: i.id, quantity: i.quantity - i.receivedQuantity })) }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['purchases'] }),
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });
  const receivePartial = useMutation({
    mutationFn: ({ p, qtys }) => api.post('/purchases/' + p.id + '/receive', { purchaseId: p.id, items: Object.entries(qtys).filter(([_, v]) => Number(v) > 0).map(([id, v]) => ({ purchaseItemId: id, quantity: Number(v) })) }),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['purchases'] }); setReceivePurchase(null); setReceiveQtys({}); },
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });
  const pay = useMutation({
    mutationFn: ({ p, amount }) => api.post('/payments', { type: 1, supplierId: p.supplierId, purchaseId: p.id, amount: Number(amount), method: 0 }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['purchases'] }),
    onError: (e) => alert(e.response?.data?.message || 'Failed'),
  });

  const addItem = () => {
    if (!prodId || !qty || !price) return;
    setItems(prev => [...prev, { productId: prodId, quantity: Number(qty), unitPrice: Number(price) }]);
    setProdId(''); setQty(''); setPrice('');
  };

  const supplierList = suppliers?.items || [];
  const productList = products?.items || [];
  const purchaseList = purchases?.items || [];

  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Purchases</h2>
      <Card><CardContent className="space-y-3">
        <h3 className="font-semibold">New Purchase</h3>
        <select value={supplierId} onChange={e => setSupplierId(e.target.value)} className="w-full border rounded px-3 py-2">
          <option value="">Select supplier</option>
          {supplierList.map(s => <option key={s.id} value={s.id}>{s.supplierName}</option>)}
        </select>
        <div className="flex gap-2">
          <select value={prodId} onChange={e => setProdId(e.target.value)} className="flex-1 border rounded px-3 py-2">
            <option value="">Product</option>
            {productList.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
          <input type="number" placeholder="Qty" value={qty} onChange={e => setQty(e.target.value)} className="w-24 border rounded px-3 py-2" />
          <input type="number" step="0.01" placeholder="Price" value={price} onChange={e => setPrice(e.target.value)} className="w-24 border rounded px-3 py-2" />
          <Button onClick={addItem}>Add</Button>
        </div>
        <ul className="text-sm space-y-1">
          {items.map((it, i) => <li key={i}>{productList.find(p => p.id === it.productId)?.name} x {it.quantity} @ {it.unitPrice}</li>)}
        </ul>
        <Button onClick={() => create.mutate({ supplierId, items })} disabled={!supplierId || items.length === 0}>Create Purchase</Button>
      </CardContent></Card>
      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Number</th><th className="text-left p-3">Supplier</th><th className="text-left p-3">Status</th><th className="text-left p-3">Total</th><th className="text-left p-3">Paid</th><th className="text-left p-3">Outstanding</th><th className="text-left p-3">Allocations</th><th className="text-left p-3">Date</th><th className="text-left p-3">Actions</th></tr></thead>
          <tbody>{purchaseList.map(p => (
            <tr key={p.id} className="border-t">
              <td className="p-3"><Link className="underline" to={`/purchases/${p.id}`}>{p.purchaseNumber}</Link></td><td className="p-3">{p.supplierName}</td><td className="p-3">{p.status}</td><td className="p-3">{p.totalAmount}</td><td className="p-3">{p.paidAmount ?? 0}</td><td className="p-3">{Math.max(0, (p.totalAmount ?? 0) - (p.paidAmount ?? 0))}</td><td className="p-3">{(p.allocations?.length ?? 0)}</td>              <td className="p-3">{new Date(p.purchaseDate).toLocaleDateString()}</td>
              <td className="p-3 flex gap-1 flex-wrap">
                {(p.status === 0 || p.status === 1) && <Button variant="secondary" onClick={() => approve.mutate(p.id)}>Approve</Button>}
                {(p.status === 2 || p.status === 3) && <Button variant="secondary" onClick={() => { setReceivePurchase(p); setReceiveQtys({}); }}>Receive</Button>}
                {p.status !== 5 && p.status !== 4 && <Button variant="danger" onClick={() => cancel.mutate(p.id)}>Cancel</Button>}
                <Button variant="secondary" onClick={() => { const amt = prompt('Amount'); if (amt) pay.mutate({ p, amount: amt }); }}>Pay</Button>
              </td>
            </tr>
          ))}</tbody>
        </table>
      </CardContent>      </Card>
      {receivePurchase && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-lg p-6 w-full max-w-2xl space-y-3">
            <h3 className="font-semibold">Receive Goods — {receivePurchase.purchaseNumber}</h3>
            <table className="w-full text-sm">
              <thead><tr><th className="text-left p-2">Product</th><th className="text-left p-2">Ordered</th><th className="text-left p-2">Received</th><th className="text-left p-2">Remaining</th><th className="text-left p-2">Receive Now</th></tr></thead>
              <tbody>
                {receivePurchase.items.map(it => (
                  <tr key={it.id} className="border-t">
                    <td className="p-2">{it.productName}</td>
                    <td className="p-2">{it.quantity}</td>
                    <td className="p-2">{it.receivedQuantity}</td>
                    <td className="p-2">{Math.max(0, it.quantity - it.receivedQuantity)}</td>
                    <td className="p-2"><input type="number" min="0" max={it.quantity - it.receivedQuantity} value={receiveQtys[it.id] ?? ''} onChange={e => setReceiveQtys(q => ({ ...q, [it.id]: e.target.value }))} className="w-20 border rounded px-2 py-1" /></td>
                  </tr>
                ))}
              </tbody>
            </table>
            <div className="flex gap-2 justify-end">
              <Button variant="secondary" onClick={() => { setReceivePurchase(null); setReceiveQtys({}); }}>Cancel</Button>
              <Button onClick={() => receivePartial.mutate({ p: receivePurchase, qtys: receiveQtys })}>Receive</Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
