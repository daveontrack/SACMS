import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

const money = (v) => `${Number(v ?? 0).toLocaleString('en-ET', { minimumFractionDigits: 2 })} ETB`;

export default function Sales() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const { data, isLoading, isError } = useQuery({
    queryKey: ['sales', page, search],
    queryFn: async () => (await api.get('/sales', { params: { page, pageSize: 20, search } })).data,
  });
  const items = data?.items || [];

  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Sales History</h2>

      <input value={search} onChange={e => { setSearch(e.target.value); setPage(1); }} placeholder="Search invoice number..." className="w-full md:w-80 border rounded px-3 py-2" />

      <Card><CardContent className="p-0 overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr>
            <th className="text-left p-3">Invoice</th><th className="text-left p-3">Customer</th><th className="text-left p-3">Date</th><th className="text-left p-3">Total</th><th className="text-left p-3">Paid</th><th className="text-left p-3">Payment</th><th className="text-left p-3">Status</th><th className="p-3"></th>
          </tr></thead>
          <tbody>
            {items.map(s => (
              <tr key={s.id} className="border-t">
                <td className="p-3">{s.invoiceNumber}</td>
                <td className="p-3">{s.customerName || 'Walk-in'}</td>
                <td className="p-3">{new Date(s.saleDate).toLocaleString('en-GB')}</td>
                <td className="p-3">{money(s.totalAmount)}</td>
                <td className="p-3">{money(s.paidAmount)}</td>
                <td className="p-3">{s.paymentStatus}</td>
                <td className="p-3">{s.status}</td>
                <td className="p-3"><Link className="text-[#2E7D32] underline" to={`/sales/${s.id}/invoice`}>View invoice</Link></td>
              </tr>
            ))}
          </tbody>
        </table>
        {isLoading && <div className="p-6 text-center text-gray-500">Loading sales...</div>}
        {isError && <div className="p-6 text-center text-red-600">Could not load sales. Check your connection and try again.</div>}
        {!isLoading && !isError && items.length === 0 && <div className="p-6 text-center text-gray-500">No sales found.</div>}
      </CardContent></Card>

      {data && data.totalCount > data.pageSize && (
        <div className="flex gap-2 items-center">
          <Button variant="secondary" onClick={() => setPage(p => Math.max(1, p - 1))} disabled={page === 1}>Prev</Button>
          <span className="text-sm">Page {data.page} of {Math.ceil(data.totalCount / data.pageSize)}</span>
          <Button variant="secondary" onClick={() => setPage(p => p + 1)} disabled={page >= Math.ceil(data.totalCount / data.pageSize)}>Next</Button>
        </div>
      )}
    </div>
  );
}