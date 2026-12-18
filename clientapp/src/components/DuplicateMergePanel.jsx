import React, { useEffect, useState } from 'react'
import { api, fmtDateTime, fmtNum } from '../api'
import { Flash, Modal, RankBadge } from './UiKit'

const COMPARE_FIELDS = [
  { key: 'memberName', label: 'Họ và tên', prop: 'name' },
  { key: 'phoneNo', label: 'Số điện thoại', prop: 'phone' },
  { key: 'idCardNo', label: 'CMT / CCCD', prop: 'idCardNo' },
  { key: 'carNo', label: 'Biển số xe', prop: 'carNo' },
  { key: 'vin', label: 'Số khung (VIN)', prop: 'vin' },
  { key: 'modelName', label: 'Dòng xe', prop: 'modelName' },
  { key: 'memAddress', label: 'Địa chỉ', prop: 'address' },
  { key: 'dlCodeRegis', label: 'Đại lý phát hành', prop: 'dealerCode' },
  { key: 'cardTypeUse', label: 'Hạng sử dụng', prop: 'cardTypeUse' },
]

export function SelectWinnerField({ label, winnerVal, loserVal, selectedSource, onSelect }) {
  const same = String(winnerVal || '').trim() === String(loserVal || '').trim()
  return (
    <div style={{ display: 'grid', gridTemplateColumns: 'minmax(110px, 140px) minmax(0, 1fr) minmax(0, 1fr)', gap: 8, alignItems: 'center', padding: '7px 10px', borderBottom: '1px solid #f1f5f9' }}>
      <div style={{ fontSize: 12, fontWeight: 700, color: '#475569' }}>{label}</div>
      <label
        style={{
          display: 'flex', alignItems: 'center', gap: 6, margin: 0, padding: '6px 8px',
          borderRadius: 7, cursor: 'pointer', fontSize: 12.5,
          border: `1px solid ${selectedSource === 'winner' ? '#00703c' : '#e2e8f0'}`,
          background: selectedSource === 'winner' ? '#ecfdf5' : '#fff',
          minWidth: 0, overflowWrap: 'anywhere',
        }}
      >
        <input type="radio" checked={selectedSource === 'winner'} onChange={() => onSelect('winner', winnerVal)} />
        <span>{winnerVal || '—'}</span>
      </label>
      <label
        style={{
          display: 'flex', alignItems: 'center', gap: 6, margin: 0, padding: '6px 8px',
          borderRadius: 7, cursor: same ? 'default' : 'pointer', fontSize: 12.5,
          border: `1px solid ${selectedSource === 'loser' ? '#0284c7' : '#e2e8f0'}`,
          background: selectedSource === 'loser' ? '#f0f9ff' : '#fff',
          opacity: same ? 0.72 : 1,
          minWidth: 0, overflowWrap: 'anywhere',
        }}
      >
        <input type="radio" disabled={same} checked={selectedSource === 'loser'} onChange={() => onSelect('loser', loserVal)} />
        <span>{loserVal || '—'}</span>
      </label>
    </div>
  )
}

export function SideBySideMergeModal({ pair, onClose, onMerged }) {
  const [swapped, setSwapped] = useState(false)
  const winner = swapped ? pair.loser : pair.winner
  const loser = swapped ? pair.winner : pair.loser

  const [picks, setPicks] = useState(() => {
    const init = {}
    for (const f of COMPARE_FIELDS) init[f.key] = 'winner'
    return init
  })
  const [busy, setBusy] = useState(false)
  const [err, setErr] = useState('')

  const mergedAvail = (Number(winner.pointAvail) || 0) + (Number(loser.pointAvail) || 0)
  const mergedTotal = (Number(winner.pointTotal) || 0) + (Number(loser.pointTotal) || 0)
  const mergedVc = (Number(winner.pointVoucher) || 0) + (Number(loser.pointVoucher) || 0)

  const submitMerge = async () => {
    setErr('')
    setBusy(true)
    try {
      const fieldSelections = {}
      for (const f of COMPARE_FIELDS) {
        fieldSelections[f.key] = picks[f.key] === 'loser' ? (loser[f.prop] || '') : (winner[f.prop] || '')
      }
      const res = await api.customerMerge({
        winnerId: winner.id,
        loserId: loser.id,
        entityType: pair.entityType || 'Member',
        fieldSelections,
        matchReasons: (pair.matchReasons || []).join(', '),
      })
      onMerged?.(res)
    } catch (e) {
      setErr(e.message || 'Không thể gộp hồ sơ.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal
      title={`Gộp hồ sơ trùng lặp (${winner.code} ⇐ ${loser.code})`}
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="button" className="btn ghost" onClick={() => setSwapped(s => !s)}>⇄ Đảo hồ sơ giữ lại</button>
          <button type="button" id="btn-confirm-merge-duplicate" className="btn" disabled={busy} onClick={submitMerge}>
            {busy ? 'Đang gộp & đối soát điểm...' : 'Xác nhận Gộp & Đối soát điểm'}
          </button>
        </>
      }
    >
      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

      <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, alignItems: 'center', marginBottom: 12 }}>
        <span className="badge warning">Độ tin cậy: {pair.confidenceScore}%</span>
        {(pair.matchReasons || []).map((r, i) => (
          <span key={i} className="badge info">{r}</span>
        ))}
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: 10, marginBottom: 14 }}>
        <div style={{ padding: 12, borderRadius: 10, border: '1px solid #a7f3d0', background: '#ecfdf5' }}>
          <div style={{ fontSize: 11, fontWeight: 700, color: '#00703c', textTransform: 'uppercase' }}>Hồ sơ giữ lại (Winner)</div>
          <div style={{ fontSize: 15, fontWeight: 800, marginTop: 2 }}>{winner.code} · {winner.name}</div>
          <div className="muted" style={{ marginTop: 4 }}>
            Điểm KD: <b>{fmtNum(winner.pointAvail)}</b> · Thẻ: {winner.cardsCount} · GD: {winner.transactionsCount} · Voucher: {winner.vouchersCount}
          </div>
        </div>
        <div style={{ padding: 12, borderRadius: 10, border: '1px solid #bae6fd', background: '#f0f9ff' }}>
          <div style={{ fontSize: 11, fontWeight: 700, color: '#0284c7', textTransform: 'uppercase' }}>Hồ sơ gộp vào (Loser → Hủy)</div>
          <div style={{ fontSize: 15, fontWeight: 800, marginTop: 2 }}>{loser.code} · {loser.name}</div>
          <div className="muted" style={{ marginTop: 4 }}>
            Điểm KD: <b>{fmtNum(loser.pointAvail)}</b> · Thẻ: {loser.cardsCount} · GD: {loser.transactionsCount} · Voucher: {loser.vouchersCount}
          </div>
        </div>
        <div style={{ padding: 12, borderRadius: 10, border: '1px solid #fde68a', background: '#fffbeb' }}>
          <div style={{ fontSize: 11, fontWeight: 700, color: '#b45309', textTransform: 'uppercase' }}>Dự toán sau đối soát gộp</div>
          <div style={{ fontSize: 15, fontWeight: 800, marginTop: 2 }}>
            {fmtNum(mergedAvail)} điểm khả dụng
          </div>
          <div className="muted" style={{ marginTop: 4 }}>
            Tổng kỳ: <b>{fmtNum(mergedTotal)}</b> · Voucher: <b>{fmtNum(mergedVc)}</b> · Chuyển {loser.transactionsCount} GD &amp; {loser.vouchersCount} voucher
          </div>
        </div>
      </div>

      <div className="table-wrap" style={{ marginBottom: 8 }}>
        <div style={{ display: 'grid', gridTemplateColumns: 'minmax(110px, 140px) minmax(0, 1fr) minmax(0, 1fr)', gap: 8, padding: '8px 10px', background: '#f8fafc', borderBottom: '1px solid #e2e8f0', fontSize: 11.5, fontWeight: 700, color: '#334155' }}>
          <div>Trường thông tin</div>
          <div>Giữ lại: {winner.code}</div>
          <div>Gộp từ: {loser.code}</div>
        </div>
        {COMPARE_FIELDS.map(f => (
          <SelectWinnerField
            key={f.key}
            label={f.label}
            winnerVal={winner[f.prop]}
            loserVal={loser[f.prop]}
            selectedSource={picks[f.key]}
            onSelect={(src) => setPicks(prev => ({ ...prev, [f.key]: src }))}
          />
        ))}
      </div>
    </Modal>
  )
}

export const DuplicateMergeModal = SideBySideMergeModal

export function EnrichCompanyButton({ customerId, size = 'xs', onEnriched }) {
  const [open, setOpen] = useState(false)
  const [loading, setLoading] = useState(false)
  const [taxCode, setTaxCode] = useState('')
  const [email, setEmail] = useState('')
  const [result, setResult] = useState(null)
  const [err, setErr] = useState('')

  const runEnrich = async (applyChanges = false) => {
    setErr('')
    setLoading(true)
    try {
      const res = await api.customerEnrich(customerId, {
        taxCode: taxCode.trim() || undefined,
        email: email.trim() || undefined,
        applyChanges,
      })
      setResult(res)
      if (applyChanges) onEnriched?.(res)
    } catch (e) {
      setErr(e.message || 'Không thể làm giàu dữ liệu.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <>
      <button
        type="button"
        className={`btn ghost ${size}`}
        onClick={(e) => {
          e.stopPropagation()
          setOpen(true)
          runEnrich(false)
        }}
        title="Làm giàu thông tin MST, Nhà mạng SĐT, Domain & Biển số/VIN"
      >
        Làm giàu
      </button>
      {open && (
        <Modal
          title={`Làm giàu dữ liệu Khách hàng / Hội viên (${customerId})`}
          size="wide"
          onClose={() => setOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setOpen(false)}>Đóng</button>
              <button type="button" className="btn ghost" disabled={loading} onClick={() => runEnrich(false)}>Phân tích lại</button>
              <button type="button" id="btn-apply-enrich" className="btn" disabled={loading} onClick={() => runEnrich(true)}>
                {loading ? 'Đang cập nhật...' : 'Áp dụng vào hồ sơ'}
              </button>
            </>
          }
        >
          {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
          {result?.applied && <Flash msg={{ ok: true, text: result.message }} />}

          <div className="form-grid" style={{ marginBottom: 12 }}>
            <div>
              <label>Mã số thuế (MST) bổ sung</label>
              <input value={taxCode} onChange={e => setTaxCode(e.target.value)} placeholder="0100100001" />
            </div>
            <div>
              <label>Email / Tên miền doanh nghiệp</label>
              <input value={email} onChange={e => setEmail(e.target.value)} placeholder="lienhe@doanhnghiep.vn" />
            </div>
          </div>

          {result && (
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: 10 }}>
              <div className="card" style={{ marginBottom: 0, padding: 12 }}>
                <div style={{ fontWeight: 700, marginBottom: 6, color: '#00703c' }}>Hồ sơ Thuế / Doanh nghiệp (MST)</div>
                <div className="muted">MST: <b className="mono">{result.taxProfile?.taxCode || '—'}</b></div>
                <div className="muted">Đơn vị: <b>{result.taxProfile?.organizationName || 'Khách hàng cá nhân'}</b></div>
                <div className="muted">Cơ quan thuế: {result.taxProfile?.taxAuthority || '—'}</div>
              </div>
              <div className="card" style={{ marginBottom: 0, padding: 12 }}>
                <div style={{ fontWeight: 700, marginBottom: 6, color: '#0284c7' }}>Nhà mạng &amp; Chuẩn hóa SĐT</div>
                <div className="muted">Chuẩn nội địa: <b className="mono">{result.phoneProfile?.normalized || '—'}</b></div>
                <div className="muted">Quốc tế E.164: <b className="mono">{result.phoneProfile?.e164 || '—'}</b></div>
                <div className="muted">Nhà mạng: <b>{result.phoneProfile?.carrier || '—'}</b></div>
              </div>
              <div className="card" style={{ marginBottom: 0, padding: 12 }}>
                <div style={{ fontWeight: 700, marginBottom: 6, color: '#7c3aed' }}>Tên miền &amp; Phân khúc B2B</div>
                <div className="muted">Email: <b>{result.domainProfile?.email || 'Chưa có'}</b></div>
                <div className="muted">Domain: <b className="mono">{result.domainProfile?.domain || '—'}</b></div>
                <div className="muted">Phân khúc: <b>{result.domainProfile?.segment || 'UNKNOWN'}</b></div>
              </div>
              <div className="card" style={{ marginBottom: 0, padding: 12 }}>
                <div style={{ fontWeight: 700, marginBottom: 6, color: '#d97706' }}>Giải mã Xe &amp; Địa bàn</div>
                <div className="muted">Biển số: <b className="mono">{result.vehicleProfile?.carNo || '—'}</b> ({result.vehicleProfile?.plateProvince || '—'})</div>
                <div className="muted">Hãng WMI: <b>{result.vehicleProfile?.wmiBrand || '—'}</b></div>
                <div className="muted">Dòng xe: <b>{result.vehicleProfile?.modelName || '—'}</b></div>
              </div>
            </div>
          )}
        </Modal>
      )}
    </>
  )
}

export function DuplicateScannerBanner({ onMerged }) {
  const [scan, setScan] = useState(null)
  const [loading, setLoading] = useState(false)
  const [expanded, setExpanded] = useState(false)
  const [activePair, setActivePair] = useState(null)
  const [flashMsg, setFlashMsg] = useState(null)

  const loadDuplicates = async () => {
    setLoading(true)
    try {
      const res = await api.customerDuplicates()
      setScan(res)
    } catch (e) {
      setFlashMsg({ ok: false, text: e.message || 'Không thể quét trùng lặp.' })
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    loadDuplicates()
  }, [])

  const pairs = scan?.pairs || []
  const recent = scan?.recentMerges || []

  return (
    <div style={{ marginBottom: 14 }}>
      {flashMsg && <Flash msg={flashMsg} onClose={() => setFlashMsg(null)} />}

      <div
        style={{
          display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 10,
          padding: '10px 14px', borderRadius: 10,
          border: `1px solid ${pairs.length > 0 ? '#fde68a' : '#a7f3d0'}`,
          background: pairs.length > 0 ? '#fffbeb' : '#ecfdf5',
        }}
      >
        <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap' }}>
          <span className={`badge ${pairs.length > 0 ? 'warning' : 'success'}`}>
            {pairs.length > 0 ? `${pairs.length} cặp trùng lặp` : 'Không có hồ sơ trùng'}
          </span>
          <span style={{ fontSize: 13, fontWeight: 600 }}>
            {pairs.length > 0
              ? `Phát hiện ${pairs.length} cặp hội viên/khách hàng có dấu hiệu trùng SĐT, CCCD hoặc Biển số/VIN (quét ${scan?.totalScanned || 0} hồ sơ).`
              : `Đã quét ${scan?.totalScanned || 0} hồ sơ hội viên & khách hàng — dữ liệu sạch, không phát hiện trùng lặp mới.`}
          </span>
        </div>
        <div className="row" style={{ gap: 6 }}>
          <button type="button" className="btn ghost xs" disabled={loading} onClick={loadDuplicates}>
            {loading ? 'Đang quét...' : 'Quét trùng lặp'}
          </button>
          {(pairs.length > 0 || recent.length > 0) && (
            <button type="button" id="btn-toggle-duplicate-list" className="btn xs" onClick={() => setExpanded(e => !e)}>
              {expanded ? 'Thu gọn' : `Xem & Gộp (${pairs.length})`}
            </button>
          )}
        </div>
      </div>

      {expanded && (
        <div className="card" style={{ marginTop: 10, marginBottom: 0, padding: 14 }}>
          {pairs.length > 0 && (
            <div className="table-wrap" style={{ marginBottom: recent.length > 0 ? 12 : 0 }}>
              <table data-no-row-detail="true">
                <thead>
                  <tr>
                    <th>Độ tin cậy &amp; Lý do</th>
                    <th>Hồ sơ giữ lại (Đề xuất)</th>
                    <th>Hồ sơ trùng (Gộp vào)</th>
                    <th className="right">Tổng điểm sau gộp</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {pairs.map(p => (
                    <tr key={p.pairKey}>
                      <td>
                        <span className="badge warning">{p.confidenceScore}%</span>
                        <div className="muted" style={{ fontSize: 11, marginTop: 4 }}>{(p.matchReasons || []).join(' · ')}</div>
                      </td>
                      <td>
                        <div><b className="mono">{p.winner.code}</b> — {p.winner.name}</div>
                        <div className="muted" style={{ fontSize: 11.5 }}>{p.winner.phone} · {p.winner.carNo || '—'} · <RankBadge rank={p.winner.cardTypeUse} /></div>
                      </td>
                      <td>
                        <div><b className="mono">{p.loser.code}</b> — {p.loser.name}</div>
                        <div className="muted" style={{ fontSize: 11.5 }}>{p.loser.phone} · {p.loser.carNo || '—'} · {fmtNum(p.loser.pointAvail)} đ · {p.loser.vouchersCount} VC</div>
                      </td>
                      <td className="right tnum">
                        <b>{fmtNum((Number(p.winner.pointAvail) || 0) + (Number(p.loser.pointAvail) || 0))}</b>
                        <div className="muted" style={{ fontSize: 11 }}>({fmtNum(p.winner.pointAvail)} + {fmtNum(p.loser.pointAvail)})</div>
                      </td>
                      <td>
                        <button type="button" className="btn xs" onClick={() => setActivePair(p)}>So sánh &amp; Gộp</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {recent.length > 0 && (
            <div>
              <div style={{ fontSize: 12, fontWeight: 700, color: '#475569', marginBottom: 6 }}>Lịch sử gộp hồ sơ gần đây ({recent.length})</div>
              <div className="table-wrap">
                <table data-no-row-detail="true">
                  <thead>
                    <tr>
                      <th>Thời gian</th>
                      <th>Hồ sơ chính</th>
                      <th>Hồ sơ đã gộp</th>
                      <th className="right">Điểm trước → sau</th>
                      <th>Chứng từ chuyển</th>
                      <th>Người gộp</th>
                    </tr>
                  </thead>
                  <tbody>
                    {recent.slice(0, 5).map(m => (
                      <tr key={m.id}>
                        <td className="mono" style={{ fontSize: 11.5 }}>{fmtDateTime(m.mergedAtUtc)}</td>
                        <td><b className="mono">{m.winnerId}</b> · {m.winnerName}</td>
                        <td className="muted"><span className="mono">{m.loserId}</span> · {m.loserName}</td>
                        <td className="right tnum">{fmtNum(m.winnerPointsBefore)} + {fmtNum(m.loserPointsBefore)} → <b>{fmtNum(m.mergedPointsAfter)}</b></td>
                        <td className="muted" style={{ fontSize: 11.5 }}>{m.relinkedTransactionsCount} GD · {m.relinkedVouchersCount} VC · {m.relinkedOrdersCount} RO</td>
                        <td>{m.mergedBy}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>
      )}

      {activePair && (
        <SideBySideMergeModal
          pair={activePair}
          onClose={() => setActivePair(null)}
          onMerged={(res) => {
            setActivePair(null)
            setFlashMsg({ ok: true, text: res.message })
            loadDuplicates()
            onMerged?.(res)
          }}
        />
      )}
    </div>
  )
}
