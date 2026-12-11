import React, { useEffect, useMemo, useState } from 'react'
import { useParams } from 'react-router-dom'
import { api, downloadCsv, exportRowsToCsv, extractList } from '../api'
import { CollapsibleFilterBar, DetailDrawer, SkeletonRows } from '../components/EnterprisePrimitives'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import { Flash, Modal, Pager, PickerField, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'

function detectPickerType(fieldName = '') {
  const n = fieldName.toLowerCase()
  if (n === 'memberno' || n === 'membernointro') return 'member'
  if (n === 'cardno') return 'card'
  if (n === 'dlcode' || n === 'dlcpcode' || n === 'dlcoderegis' || n === 'mdcpo_dlcpcode') return 'dealer'
  if (n === 'mst') return 'nnt'
  if (n === 'prprogramcode') return 'promotion'
  if (n === 'voucherno') return 'memberVoucher'
  if (n === 'expensetype') return 'expenseType'
  if (n === 'cardtype' || n === 'cardtypeuse' || n === 'cardtypeinit') return 'cardType'
  if (n === 'modelcode') return 'carModel'
  if (n === 'provincecode') return 'province'
  if (n === 'districtcode') return 'district'
  if (n === 'usercode') return 'sysUser'
  if (n === 'groupcode') return 'sysGroup'
  if (n === 'customercodesys') return 'customer'
  return null
}

export default function GenericModulePage() {
  const { moduleId } = useParams()
  const mod = useMemo(() => CATALOG_REGISTRY.find(x => x.id === moduleId) || CATALOG_REGISTRY[0], [moduleId])

  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [hiddenCols, setHiddenCols] = useState({})
  const [showColPicker, setShowColPicker] = useState(false)
  const [filters, setFilters] = useState({})
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [editModal, setEditModal] = useState(null)
  const [detailRow, setDetailRow] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  useEffect(() => {
    setPage(1); setFilters({}); setHiddenCols({}); setMsg(null); setEditModal(null); setDetailRow(null)
  }, [mod?.id])

  const load = async (p = page, f = filters, ps = pageSize) => {
    if (!mod || !mod.listPath) return
    setLoading(true)
    try {
      const clean = {}
      for (const [k, v] of Object.entries(f)) {
        if (v !== undefined && v !== null && String(v).trim() !== '') clean[k] = v
      }
      clean.Ft_PageIndex = p - 1
      clean.Ft_PageSize = ps
      const res = await api.call(mod.listPath, mod.listMethod || 'GET', clean)
      const ext = extractList(res)
      const allItems = ext.items || []
      setRows(allItems)
      setTotal(ext.total || allItems.length)
    } catch (e) { flash(false, e.message); setRows([]); setTotal(0) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(page, filters, pageSize) }, [mod?.id, page, pageSize])

  if (!mod) return <div className="card">Không tìm thấy phân hệ.</div>

  const allCols = useMemo(() => {
    if (rows.length > 0) {
      return Object.keys(rows[0]).filter(k => {
        const v = rows[0][k]
        if (v !== null && typeof v === 'object') return false
        return !['userPassword'].includes(k)
      })
    }
    return mod.fields.map(f => f.name)
  }, [rows, mod])

  const cols = useMemo(() => allCols.filter(c => !hiddenCols[c]), [allCols, hiddenCols])

  const fieldLabelMap = useMemo(() => {
    const map = {}
    for (const f of (mod?.fields || [])) {
      if (f?.name) map[f.name.toLowerCase()] = f.label || f.name
    }
    return map
  }, [mod])

  const colLabel = (c) => fieldLabelMap[String(c || '').toLowerCase()] || c

  const displayRows = useMemo(() => {
    if (rows.length <= pageSize) return rows
    const start = (page - 1) * pageSize
    return rows.slice(start, start + pageSize)
  }, [rows, page, pageSize])

  const getRowKey = (row) => {
    const val = getPropCI(row, mod.keyParam)
    if (val !== undefined && val !== null && val !== '') return String(val)
    const firstKey = Object.keys(row).find(k => k.toLowerCase().endsWith('code') || k.toLowerCase().endsWith('no') || k.toLowerCase() === 'id')
    return firstKey ? String(row[firstKey]) : ''
  }

  const doDelete = async (row) => {
    const k = getRowKey(row)
    if (!k || !mod.deletePath) return flash(false, 'Không xác định được khóa bản ghi để xóa.')
    try {
      const body = mod.wrapMode === 'object' && mod.wrapKey
        ? { [mod.keyParam]: k, [mod.wrapKey]: { [mod.keyParam]: k }, FlagIsDelete: '1' }
        : { [mod.keyParam]: k }
      await api.call(mod.deletePath, mod.deleteMethod || 'POST', body)
      flash(true, `Đã xóa bản ghi ${k}!`)
      setDetailRow(null)
      load(page, filters)
    } catch (e) { flash(false, e.message) }
  }

  const activeFilterCount = Object.values(filters).filter(v => v !== undefined && v !== null && String(v).trim() !== '').length

  useVinaPageExport({
    label: mod.title,
    onExcel: () => api.exportTableXlsx({
      title: mod.title,
      sheetName: mod.code || 'DanhMucMaster',
      fileName: `${mod.code || mod.id}.xlsx`,
      columns: cols.map(c => ({ header: colLabel(c), key: c, width: 20 })),
      rows
    }),
    onPdf: () => api.exportTablePdf({
      title: mod.title,
      subtitle: `Phân hệ ${mod.code || mod.id} · ${rows.length} bản ghi`,
      sheetName: mod.code || 'DanhMucMaster',
      fileName: `${mod.code || mod.id}.pdf`,
      columns: cols.slice(0, 10).map(c => ({ header: colLabel(c), key: c, width: 16 })),
      rows,
      orientation: 'landscape'
    })
  }, [mod.id, mod.code, mod.title, cols, rows])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">{mod.title}</h1>
          <div className="muted">Phân hệ: {mod.group} · Nhấn vào dòng bất kỳ để xem chi tiết</div>
        </div>
        <div className="row">
          <button
            type="button"
            className="btn ghost sm"
            onClick={() => setShowColPicker(v => !v)}
          >
            Cột hiển thị ({cols.length}/{allCols.length})
          </button>
          {mod.createPath && (
            <button type="button" className="btn sm" onClick={() => {
              const init = {}
              mod.fields.forEach(f => { init[f.name] = f.name.toLowerCase() === 'flagactive' ? '1' : '' })
              setEditModal({ mode: 'create', row: init })
            }}>+ Thêm mới</button>
          )}
        </div>
      </div>

      {showColPicker && allCols.length > 0 && (
        <div className="filter-bar" style={{ gap: 10 }}>
          {allCols.map(c => (
            <label key={c} className="row" style={{ margin: 0, gap: 4, fontSize: 12 }}>
              <input
                type="checkbox"
                checked={!hiddenCols[c]}
                onChange={() => setHiddenCols(prev => ({ ...prev, [c]: !prev[c] }))}
              />
              <span>{colLabel(c)}</span>
            </label>
          ))}
        </div>
      )}

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <CollapsibleFilterBar
        title={`Bộ lọc ${mod.title}`}
        activeCount={activeFilterCount}
        onSearch={() => { setPage(1); load(1, filters) }}
        onReset={() => { setFilters({}); setPage(1); load(1, {}) }}
      >
        {(mod.filters.length > 0 ? mod.filters : [{ name: 'KeyWord', label: 'Từ khóa', type: 'text' }]).map(fl => {
          const ptype = detectPickerType(fl.name)
          if (ptype) {
            return (
              <PickerField key={fl.name} label={fl.label} type={ptype} value={filters[fl.name] || ''} onChange={v => setFilters(prev => ({ ...prev, [fl.name]: v }))} />
            )
          }
          return (
            <div key={fl.name}>
              <label>{fl.label}</label>
              <input
                type={fl.type === 'date' ? 'date' : fl.type === 'number' ? 'number' : 'text'}
                value={filters[fl.name] || ''}
                onChange={e => setFilters(prev => ({ ...prev, [fl.name]: e.target.value }))}
                onKeyDown={e => e.key === 'Enter' && (setPage(1), load(1, filters))}
              />
            </div>
          )
        })}
      </CollapsibleFilterBar>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              {cols.map(c => <th key={c}>{colLabel(c)}</th>)}
              {(mod.updatePath || mod.deletePath) && <th>Thao tác</th>}
            </tr>
          </thead>
          <tbody>
            {loading && <SkeletonRows cols={cols.length + 1} rows={5} />}
            {!loading && displayRows.length === 0 && <tr><td colSpan={cols.length + 1} className="center muted" style={{ padding: 20 }}>Chưa có dữ liệu.</td></tr>}
            {!loading && displayRows.map((row, idx) => (
              <tr key={getRowKey(row) + '_' + idx} className="clickable" onClick={() => setDetailRow(row)}>
                {cols.map((c, cIdx) => {
                  const val = row[c]
                  if (c.toLowerCase().includes('status') || c.toLowerCase() === 'flagactive') {
                    return <td key={c}><StatusBadge value={val} /></td>
                  }
                  if (cIdx === 0) {
                    return (
                      <td key={c}>
                        <button type="button" className="code-link" onClick={e => { e.stopPropagation(); setDetailRow(row) }}>
                          {val === null || val === undefined || val === '' ? '—' : String(val)}
                        </button>
                      </td>
                    )
                  }
                  return <td key={c} className={c.toLowerCase().endsWith('code') || c.toLowerCase().endsWith('no') ? 'mono' : ''}>{val === null || val === undefined || val === '' ? '—' : String(val)}</td>
                })}
                {(mod.updatePath || mod.deletePath) && (
                  <td onClick={e => e.stopPropagation()}>
                    <div className="row" style={{ gap: 4 }}>
                      {mod.updatePath && <button type="button" className="btn ghost xs" onClick={() => setEditModal({ mode: 'edit', row, key: getRowKey(row) })}>Sửa</button>}
                      {mod.deletePath && <button type="button" className="btn danger xs" onClick={() => doDelete(row)}>Xóa</button>}
                    </div>
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Pager
        page={page}
        pageSize={pageSize}
        total={total}
        onPage={setPage}
        onPageSize={ps => { setPageSize(ps); setPage(1) }}
      />

      {detailRow && (
        <DetailDrawer
          title={`Chi tiết ${mod.title}`}
          subtitle={getRowKey(detailRow)}
          narrow
          onClose={() => setDetailRow(null)}
          headerExtra={
            <div className="row" style={{ gap: 6 }}>
              {mod.updatePath && (
                <button type="button" className="btn ghost sm" onClick={() => { const r = detailRow; setDetailRow(null); setEditModal({ mode: 'edit', row: r, key: getRowKey(r) }) }}>
                  Chỉnh sửa
                </button>
              )}
              {mod.deletePath && (
                <button type="button" className="btn danger sm" onClick={() => doDelete(detailRow)}>Xóa</button>
              )}
            </div>
          }
        >
          <div className="dl">
            {Object.entries(detailRow).filter(([, v]) => v === null || typeof v !== 'object').map(([k, v]) => (
              <div className="dl-item" key={k}>
                <span className="k">{colLabel(k)}</span>
                <span className="v">{v === null || v === undefined || v === '' ? '—' : String(v)}</span>
              </div>
            ))}
          </div>
        </DetailDrawer>
      )}

      {editModal && (
        <GenericEditModal
          mod={mod}
          mode={editModal.mode}
          initialRow={editModal.row}
          editKey={editModal.key}
          onClose={() => setEditModal(null)}
          onSaved={(text) => { setEditModal(null); flash(true, text); load(page, filters) }}
        />
      )}
    </div>
  )
}

function GenericEditModal({ mod, mode, initialRow, editKey, onClose, onSaved }) {
  const [form, setForm] = useState(() => {
    const obj = {}
    mod.fields.forEach(f => {
      const existing = getPropCI(initialRow, f.name)
      obj[f.name] = existing !== undefined && existing !== null ? String(existing) : ''
    })
    return obj
  })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const item = {}
      mod.fields.forEach(f => {
        const raw = form[f.name]
        if (f.type === 'number') {
          if (raw !== '' && raw !== undefined) item[f.name] = Number(raw)
        } else if (f.type === 'checkbox') {
          item[f.name] = raw === 'true' || raw === true
        } else {
          if (raw !== '' || f.required) item[f.name] = raw ?? ''
        }
      })

      let payload = item
      if (mod.wrapMode === 'object' && mod.wrapKey) {
        payload = { ...(mod.extraWrap || {}), [mod.wrapKey]: item }
      } else if (mod.wrapMode === 'list' && mod.wrapKey) {
        payload = {
          ...(mod.extraWrap || {}),
          ...(item[mod.keyParam] !== undefined ? { [mod.keyParam]: item[mod.keyParam] } : {}),
          [mod.wrapKey]: [item],
          Scoped: false
        }
      }

      if (mode === 'create') {
        await api.call(mod.createPath, mod.createMethod || 'POST', payload)
        onSaved(`Đã thêm mới ${mod.title} thành công!`)
      } else {
        await api.call(mod.updatePath, mod.updateMethod || 'POST', payload)
        onSaved(`Đã cập nhật ${mod.title} (${editKey}) thành công!`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`${mode === 'create' ? 'Thêm mới' : 'Cập nhật'} — ${mod.title}`}
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="gen-edit-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu dữ liệu'}</button>
        </>
      }
    >
      <form id="gen-edit-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          {mod.fields.map(f => {
            const ptype = detectPickerType(f.name)
            const isKeyEdit = mode === 'edit' && f.name.toLowerCase() === mod.keyParam.toLowerCase()
            if (ptype && !isKeyEdit) {
              return (
                <PickerField key={f.name} label={f.label} type={ptype} required={f.required} value={form[f.name]} onChange={v => setForm(p => ({ ...p, [f.name]: v }))} />
              )
            }
            if (f.name.toLowerCase() === 'flagactive') {
              return (
                <div key={f.name}>
                  <label>{f.label}</label>
                  <select value={form[f.name] || '1'} onChange={e => setForm(p => ({ ...p, [f.name]: e.target.value }))}>
                    <option value="1">Hoạt động (1)</option><option value="0">Ngưng (0)</option>
                  </select>
                </div>
              )
            }
            return (
              <div key={f.name}>
                <label>{f.label}{f.required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>
                <input
                  type={f.type === 'date' ? 'date' : f.type === 'number' ? 'number' : 'text'}
                  step={f.type === 'number' ? 'any' : undefined}
                  required={f.required}
                  readOnly={isKeyEdit}
                  value={form[f.name] ?? ''}
                  onChange={e => setForm(p => ({ ...p, [f.name]: e.target.value }))}
                />
              </div>
            )
          })}
        </div>
      </form>
    </Modal>
  )
}
