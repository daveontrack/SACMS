import { useParams, Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';

const money = (v) => `${Number(v ?? 0).toLocaleString('en-ET', { minimumFractionDigits: 2 })} ETB`;
const date = (v) => v ? new Date(v).toLocaleString('en-GB') : '-';

export default function CustomerDetails() {
  const { id } = useParams();
  const customer = useQuery({ queryKey: ['customer', id], queryFn: async () => (await api.get(`/customers/${id}`)).data });
  const balance = useQuery({ queryKey: ['customer-balance', id], queryFn: async () => (await api.get(`/customers/${id}/balance`)).data });
  const tx = useQuery({ queryKey: ['customer-tx', id], queryFn: async () => (await api.get(`/customers/${id}/transactions`)).data });
  const sales = useQuery({ queryKey: ['customer-sales', id], queryFn: async () => (await api.get(`/sales/customer/${id}`)).data });
  const payments = useQuery({ queryKey: ['customer-payments', id], queryFn: async () => (await api.get(`/payments/customer/${id}`)).data });

  if (customer.isLoading) return <div className="p-6">Loading customer...</div>;
  if (customer.isError) return <div className="p-6 text-red-600">Unable to load customer. <Link className="underline" to="/customers">Back to customers</Link></div>;
  const c = customer.data;

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">{c.fullName}</h2>
        <Link to="/customers" className="text-sm underline">Back to customers</Link>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
        <Card><CardContent>
          <div className="text-xs text-gray-500">Profile</div>
          <div className="mt-2 text-sm space-y-1">
            <div>Code: {c.customerCode || '-'}</div>
            <div>Phone: {c.phone}</div>
            <div>Email: {c.email || '-'}</div>
            <div>Region: {c.region || '-'}</div>
            <div>Type: {c.customerType}</div>
          </div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Credit</div>
          <div className="mt-2 text-sm space-y-1">
            <div>Credit limit: {money(balance.data?.creditLimit ?? c.creditLimit)}</div>
            <div>Outstanding: <span className="font-semibold">{money(balance.data?.outstandingBalance ?? c.outstandingBalance)}</span></div>
            <div>Available: {money(balance.data?.availableCredit ?? c.availableCredit)}</div>
          </div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Status</div>
          <div className="mt-2 text-sm space-y-1">
            <div>{c.isActive ? 'Active' : 'Inactive'}</div>
            <div>Purchases: {sales.data?.length ?? 0}</div>
            <div>Payments: {payments.data?.length ?? 0}</div>
          </div>
        </CardContent></Card>
      </div>

      <Card><CardContent className="p-0">
        <h3 className="p-3 font-semibold">Transaction history</h3>
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr>
            <th className="text-left p-3">Date</th><th className="text-left p-3">Type</th><th className="text-left p-3">Reference</th><th className="text-left p-3">Amount</th><th className="text-left p-3">Status</th>
          </tr></thead>
          <tbody>
            {(tx.data?.items || []).map((t, i) => (
              <tr key={i} className="border-t">
                <td className="p-3">{date(t.date)}</td>
                <td className="p-3">{t.type}</td>
                <td className="p-3">{t.reference}</td>
                <td className="p-3">{money(t.amount)}</td>
                <td className="p-3">{t.status}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {tx.isLoading && <div className="p-4 text-gray-500">Loading transactions...</div>}
        {!tx.isLoading && (tx.data?.items || []).length === 0 && <div className="p-4 text-gray-500">No transactions yet.</div>}
      </CardContent></Card>

      <Card><CardContent className="p-0">
        <h3 className="p-3 font-semibold">Payments</h3>
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr>
            <th className="text-left p-3">Payment #</th><th className="text-left p-3">Date</th><th className="text-left p-3">Method</th><th className="text-left p-3">Amount</th><th className="text-left p-3">Status</th>
          </tr></thead>
          <tbody>
            {(payments.data || []).map(p => (
              <tr key={p.id} className="border-t">
                <td className="p-3">{p.paymentNumber}</td>
                <td className="p-3">{date(p.paymentDate)}</td>
                <td className="p-3">{p.method}</td>
                <td className="p-3">{money(p.amount)}</td>
                <td className="p-3">{p.status}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {!payments.isLoading && (payments.data || []).length === 0 && <div className="p-4 text-gray-500">No payments recorded.</div>}
      </CardContent></Card>
    </div>
  );
}