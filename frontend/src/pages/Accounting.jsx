import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Accounting() {
  const qc = useQueryClient();
  const { data: accounts } = useQuery({ queryKey: ['accounts'], queryFn: async () => (await api.get('/accounting/accounts')).data });
  const { data: cashbanks } = useQuery({ queryKey: ['cashbanks'], queryFn: async () => (await api.get('/cashbank')).data });
  const { data: periods } = useQuery({ queryKey: ['periods'], queryFn: async () => (await api.get('/accounting/periods')).data });
  const { data: journals } = useQuery({ queryKey: ['journal'], queryFn: async () => (await api.get('/accounting/journal')).data });
  const { data: tb } = useQuery({ queryKey: ['trial-balance'], queryFn: async () => (await api.get('/accounting/trial-balance')).data });
  const { data: pl } = useQuery({ queryKey: ['profit-loss'], queryFn: async () => (await api.get('/accounting/profit-loss')).data });
  const { data: bs } = useQuery({ queryKey: ['balance-sheet'], queryFn: async () => (await api.get('/accounting/balance-sheet')).data });

  const [desc, setDesc] = useState('');
  const [accCode, setAccCode] = useState('');
  const [accName, setAccName] = useState('');
  const [accType, setAccType] = useState('0');
  const [periodName, setPeriodName] = useState('');
  const [cbName, setCbName] = useState('');
  const [cbType, setCbType] = useState('0');
  const [cbBalance, setCbBalance] = useState('');
  const [txAccount, setTxAccount] = useState('');
  const [txType, setTxType] = useState('0');
  const [txAmount, setTxAmount] = useState('');
  const [txRef, setTxRef] = useState('');
  const [trFrom, setTrFrom] = useState('');
  const [trTo, setTrTo] = useState('');
  const [trAmount, setTrAmount] = useState('');
  const [trRef, setTrRef] = useState('');
  const [viewTxAccount, setViewTxAccount] = useState('');
  const [recAccount, setRecAccount] = useState('');
  const [recStart, setRecStart] = useState('');
  const [recEnd, setRecEnd] = useState('');
  const [recStmt, setRecStmt] = useState('');
  const [pStart, setPStart] = useState('');
  const [pEnd, setPEnd] = useState('');
  const [lines, setLines] = useState([{ accountId: '', debit: '', credit: '' }]);

  const create = useMutation({
    mutationFn: (payload) => api.post('/accounting/journal', payload),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['journal'] }); qc.invalidateQueries({ queryKey: ['trial-balance'] }); },
  });
  const createAcc = useMutation({
    mutationFn: (payload) => api.post('/accounting/accounts', payload),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['accounts'] }),
  });
  const createPeriod = useMutation({
    mutationFn: (payload) => api.post('/accounting/periods', payload),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['periods'] }),
  });
  const closePeriod = useMutation({
    mutationFn: (id) => api.post(`/accounting/periods/${id}/close`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['periods'] }),
  });
  const createCb = useMutation({
    mutationFn: (payload) => api.post('/cashbank', payload),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['cashbanks'] }),
  });
  const recordTx = useMutation({
    mutationFn: ({ id, payload }) => api.post(`/cashbank/${id}/transactions`, payload),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['cashbanks'] }),
  });
  const transferMut = useMutation({
    mutationFn: (payload) => api.post('/cashbank/transfer', payload),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['cashbanks'] }),
  });
  const reconcileMut = useMutation({
    mutationFn: (id) => api.post(`/cashbank/transactions/${id}/reconcile`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['cashbanks'] }),
  });
  const createRec = useMutation({
    mutationFn: ({ id, payload }) => api.post(`/cashbank/${id}/reconciliations`, payload),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['cashbanks'] }),
  });
  const { data: recList } = useQuery({
    queryKey: ['reconciliations', recAccount],
    queryFn: async () => recAccount ? (await api.get(`/cashbank/${recAccount}/reconciliations`)).data : [],
    enabled: !!recAccount,
  });
  const { data: txList } = useQuery({
    queryKey: ['cashbank-tx', viewTxAccount],
    queryFn: async () => viewTxAccount ? (await api.get(`/cashbank/${viewTxAccount}/transactions`)).data : [],
    enabled: !!viewTxAccount,
  });

  const submit = () => {
    create.mutate({ description: desc, lines: lines.map(l => ({ accountId: l.accountId, debit: Number(l.debit) || 0, credit: Number(l.credit) || 0 })) });
  };

  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Accounting</h2>
      <Card><CardContent>
        <h3 className="font-semibold mb-2">Chart of Accounts</h3>
        <ul className="text-sm space-y-1 max-h-48 overflow-auto">
          {(accounts || []).map(a => <li key={a.id} className="flex justify-between items-center">{a.code} - {a.name} ({a.type}) <button className="text-blue-600 text-xs" onClick={() => { const n = prompt('New name', a.name); if (n) api.put(`/accounting/accounts/${a.id}`, { code: a.code, name: n, type: 0 }).then(() => qc.invalidateQueries({ queryKey: ['accounts'] })); }}>Edit</button></li>)}
        </ul>
      </CardContent></Card>
      <Card><CardContent>
        <h3 className="font-semibold mb-2">Create Account</h3>
        <div className="flex flex-wrap gap-2 mb-2">
          <input placeholder="Code" value={accCode} onChange={e => setAccCode(e.target.value)} className="border rounded px-2 py-1" />
          <input placeholder="Name" value={accName} onChange={e => setAccName(e.target.value)} className="border rounded px-2 py-1" />
          <select value={accType} onChange={e => setAccType(e.target.value)} className="border rounded px-2 py-1">
            <option value="0">Asset</option><option value="1">Liability</option><option value="2">Equity</option><option value="3">Revenue</option><option value="4">Expense</option>
          </select>
          <Button onClick={() => createAcc.mutate({ code: accCode, name: accName, type: Number(accType) })}>Create</Button>
        </div>
      </CardContent></Card>
      <Card><CardContent>
        <h3 className="font-semibold mb-2">Financial Periods</h3>
        <div className="flex flex-wrap gap-2 mb-2">
          <input placeholder="Name" value={periodName} onChange={e => setPeriodName(e.target.value)} className="border rounded px-2 py-1" />
          <input type="date" value={pStart} onChange={e => setPStart(e.target.value)} className="border rounded px-2 py-1" />
          <input type="date" value={pEnd} onChange={e => setPEnd(e.target.value)} className="border rounded px-2 py-1" />
          <Button onClick={() => createPeriod.mutate({ name: periodName, startDate: pStart, endDate: pEnd })}>Create</Button>
        </div>
        <ul className="text-sm space-y-1 max-h-32 overflow-auto">
          {(periods || []).map(p => <li key={p.id} className="flex justify-between items-center">{p.name} ({p.isClosed ? 'Closed' : 'Open'}) <Button variant="secondary" onClick={() => closePeriod.mutate(p.id)}>Close</Button></li>)}
        </ul>
      </CardContent></Card>
      <Card><CardContent>
        <h3 className="font-semibold mb-2">Cash & Bank Accounts</h3>
        <div className="flex flex-wrap gap-2 mb-2">
          <input placeholder="Name" value={cbName} onChange={e => setCbName(e.target.value)} className="border rounded px-2 py-1" />
          <select value={cbType} onChange={e => setCbType(e.target.value)} className="border rounded px-2 py-1">
            <option value="0">Cash</option><option value="1">Bank</option>
          </select>
          <input placeholder="Opening Balance" value={cbBalance} onChange={e => setCbBalance(e.target.value)} className="border rounded px-2 py-1" />
          <Button onClick={() => createCb.mutate({ name: cbName, type: Number(cbType), openingBalance: Number(cbBalance) || 0 })}>Create</Button>
        </div>
        <ul className="text-sm space-y-1 max-h-32 overflow-auto">
          {(cashbanks || []).map(c => <li key={c.id}>{c.name} {c.accountNumber ? `(${c.accountNumber.replace(/.(?=.{4})/g, '*')})` : ''} ({c.type === 0 ? 'Cash' : 'Bank'}) - Balance: {c.balance}</li>)}
        </ul>
        <div className="flex flex-wrap gap-2 mt-2">
          <select value={txAccount} onChange={e => setTxAccount(e.target.value)} className="border rounded px-2 py-1">
            <option value="">Account</option>
            {(cashbanks || []).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
          <select value={txType} onChange={e => setTxType(e.target.value)} className="border rounded px-2 py-1">
            <option value="0">Deposit</option><option value="1">Withdrawal</option>
          </select>
          <input placeholder="Amount" value={txAmount} onChange={e => setTxAmount(e.target.value)} className="border rounded px-2 py-1" />
          <input placeholder="Reference" value={txRef} onChange={e => setTxRef(e.target.value)} className="border rounded px-2 py-1" />
          <Button onClick={() => recordTx.mutate({ id: txAccount, payload: { type: Number(txType), amount: Number(txAmount), reference: txRef } })}>Record</Button>
        </div>
        <div className="flex flex-wrap gap-2 mt-2">
          <select value={trFrom} onChange={e => setTrFrom(e.target.value)} className="border rounded px-2 py-1"><option value="">From</option>{(cashbanks || []).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}</select>
          <select value={trTo} onChange={e => setTrTo(e.target.value)} className="border rounded px-2 py-1"><option value="">To</option>{(cashbanks || []).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}</select>
          <input placeholder="Amount" value={trAmount} onChange={e => setTrAmount(e.target.value)} className="border rounded px-2 py-1" />
          <input placeholder="Reference" value={trRef} onChange={e => setTrRef(e.target.value)} className="border rounded px-2 py-1" />
          <Button onClick={() => transferMut.mutate({ fromId: trFrom, toId: trTo, amount: Number(trAmount), reference: trRef })}>Transfer</Button>
        </div>
        <div className="mt-2">
          <select value={viewTxAccount} onChange={e => setViewTxAccount(e.target.value)} className="border rounded px-2 py-1 mb-2">
            <option value="">View transactions for...</option>
            {(cashbanks || []).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
          <ul className="text-sm space-y-1 max-h-40 overflow-auto">
            {(txList || []).map(t => <li key={t.id} className="flex justify-between items-center">{t.type} {t.amount} {t.reference} {t.reconciled ? '✓' : <button className="text-blue-600 text-xs" onClick={() => reconcileMut.mutate(t.id)}>Reconcile</button>}</li>)}
          </ul>
        </div>
        <div className="mt-2 border-t pt-2">
          <h4 className="font-semibold text-sm mb-1">Reconciliation</h4>
          <div className="flex flex-wrap gap-2 mb-2">
            <select value={recAccount} onChange={e => setRecAccount(e.target.value)} className="border rounded px-2 py-1"><option value="">Account</option>{(cashbanks || []).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}</select>
            <input type="date" value={recStart} onChange={e => setRecStart(e.target.value)} className="border rounded px-2 py-1" />
            <input type="date" value={recEnd} onChange={e => setRecEnd(e.target.value)} className="border rounded px-2 py-1" />
            <input placeholder="Statement Balance" value={recStmt} onChange={e => setRecStmt(e.target.value)} className="border rounded px-2 py-1" />
            <Button onClick={() => createRec.mutate({ id: recAccount, payload: { periodStart: recStart, periodEnd: recEnd, statementBalance: Number(recStmt) } })}>Save</Button>
          </div>
          <ul className="text-sm space-y-1 max-h-32 overflow-auto">
            {(recList || []).map(r => <li key={r.id}>{r.periodStart?.substring(0,10)} to {r.periodEnd?.substring(0,10)} | Stmt: {r.statementBalance} Book: {r.bookBalance} Diff: {r.difference} {r.isFinalized ? '✓' : ''}</li>)}
          </ul>
        </div>
      </CardContent></Card>
      <Card><CardContent>
        <h3 className="font-semibold mb-2">Create Journal Entry</h3>
        <input placeholder="Description" value={desc} onChange={e => setDesc(e.target.value)} className="border rounded px-3 py-2 w-full mb-2" />
        {lines.map((l, i) => (
          <div key={i} className="flex gap-2 mb-2">
            <select value={l.accountId} onChange={e => { const c = [...lines]; c[i].accountId = e.target.value; setLines(c); }} className="border rounded px-2 py-1 flex-1">
              <option value="">Account</option>
              {(accounts || []).map(a => <option key={a.id} value={a.id}>{a.code} {a.name}</option>)}
            </select>
            <input placeholder="Debit" value={l.debit} onChange={e => { const c = [...lines]; c[i].debit = e.target.value; setLines(c); }} className="border rounded px-2 py-1 w-24" />
            <input placeholder="Credit" value={l.credit} onChange={e => { const c = [...lines]; c[i].credit = e.target.value; setLines(c); }} className="border rounded px-2 py-1 w-24" />
          </div>
        ))}
        <div className="flex gap-2">
          <Button variant="secondary" onClick={() => setLines([...lines, { accountId: '', debit: '', credit: '' }])}>Add Line</Button>
          <Button onClick={submit}>Post</Button>
        </div>
      </CardContent></Card>
      <Card><CardContent>
        <h3 className="font-semibold mb-2">Journal Entries</h3>
        <ul className="text-sm space-y-1 max-h-48 overflow-auto">
          {(journals || []).map(j => <li key={j.id}>{j.entryNumber} - {j.description} ({j.isPosted ? 'Posted' : 'Draft'})</li>)}
        </ul>
      </CardContent></Card>
      <Card><CardContent><h3 className="font-semibold mb-2">Trial Balance</h3><pre className="text-xs overflow-auto max-h-48 bg-gray-50 p-3 rounded">{JSON.stringify(tb, null, 2)}</pre></CardContent></Card>
      <Card><CardContent><h3 className="font-semibold mb-2">Profit & Loss</h3><pre className="text-xs overflow-auto max-h-48 bg-gray-50 p-3 rounded">{JSON.stringify(pl, null, 2)}</pre></CardContent></Card>
      <Card><CardContent><h3 className="font-semibold mb-2">Balance Sheet</h3><pre className="text-xs overflow-auto max-h-48 bg-gray-50 p-3 rounded">{JSON.stringify(bs, null, 2)}</pre></CardContent></Card>
    </div>
  );
}