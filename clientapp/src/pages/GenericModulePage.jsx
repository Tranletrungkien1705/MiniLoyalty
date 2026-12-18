import React, { useEffect, useMemo, useState } from 'react'
import { useParams } from 'react-router-dom'
import { api, downloadCsv, exportRowsToCsv, extractList } from '../api'
import { CollapsibleFilterBar, DetailDrawer, SkeletonRows } from '../components/EnterprisePrimitives'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import { Flash, Modal, Pager, PickerField, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'

function splitMediaList(raw = '') {
  const s = String(raw || '').trim()
  if (!s) return []
  return s.split(/(?:\r?\n|;\s*(?=https?:|data:|\/)|,\s*(?=https?:|data:|\/))/i).map(x => x.trim()).filter(Boolean)
}

function isVideoMediaSrc(src = '') {
  const s = String(src || '').trim()
  return /^data:video\//i.test(s) || /\.(mp4|webm|mov|m4v)(\?|$)/i.test(s)
}

function isPdfMediaSrc(src = '') {
  const s = String(src || '').trim()
  return /^data:application\/pdf/i.test(s) || /\.pdf(\?|$)/i.test(s)
}

function buildCatalogSvgDataUrl(code = '', title = '') {
  const c = String(code || 'LOYALTY').slice(0, 12).replace(/[<>&"']/g, '')
  const t = String(title || 'Danh mục').slice(0, 22).replace(/[<>&"']/g, '')
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 140 90"><defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0%" stop-color="#fffbeb"/><stop offset="100%" stop-color="#fde68a"/></linearGradient></defs><rect width="140" height="90" rx="10" fill="url(#g)" stroke="#b45309" stroke-opacity="0.35"/><text x="12" y="38" font-family="Segoe UI,Arial,sans-serif" font-size="14" font-weight="800" fill="#92400e">${c}</text><text x="12" y="60" font-family="Segoe UI,Arial,sans-serif" font-size="10" font-weight="600" fill="#334155">${t}</text></svg>`
  return `data:image/svg+xml;utf8,${encodeURIComponent(svg)}`
}

function getRowMediaExtras(modId, rowKey) {
  if (!modId || !rowKey) return { imageUrl: '', mediaUrls: '' }
  try {
    const raw = localStorage.getItem(`miniloyalty_media_${modId}_${rowKey}`)
    if (raw) return JSON.parse(raw)
  } catch (err) {
    console.warn('[VinaCore] localStorage read failed:', err?.message || err)
  }
  return { imageUrl: '', mediaUrls: '' }
}

function saveRowMediaExtras(modId, rowKey, extras) {
  if (!modId || !rowKey) return
  try {
    localStorage.setItem(`miniloyalty_media_${modId}_${rowKey}`, JSON.stringify(extras || {}))
  } catch (err) {
    console.warn('[VinaCore] localStorage write failed:', err?.message || err)
  }
}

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
  const [mediaTick, setMediaTick] = useState(0)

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

  const cols = useMemo(() => {
    const visible = allCols.filter(c => !hiddenCols[c])
    return Object.keys(hiddenCols).length === 0 ? visible.slice(0, 7) : visible
  }, [allCols, hiddenCols])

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

  const hasMediaCatalog = useMemo(() => {
    const ids = new Set(['osinos', 'mst-car-model', 'mst-car-brand', 'inv-ftemp-print', 'crd-member-change-info', 'prm-car-new', 'mst-card-type'])
    return ids.has(mod?.id) || (mod?.fields || []).some(f => f.type === 'media-image' || f.type === 'media-file')
  }, [mod])

  const resolveRowPrimaryImage = (row) => {
    const rk = getRowKey(row)
    const ex = getRowMediaExtras(mod?.id, rk)
    const raw = ex.imageUrl
      || getPropCI(row, 'ImageUrl')
      || getPropCI(row, 'LogoFilePath')
      || getPropCI(row, 'BackgroundFilePath')
      || ''
    const first = splitMediaList(raw)[0]
    if (first && !isVideoMediaSrc(first) && !isPdfMediaSrc(first)) return first
    const label = getPropCI(row, 'ModelName') || getPropCI(row, 'BrandName') || getPropCI(row, 'Name') || getPropCI(row, 'Title') || mod?.title
    return buildCatalogSvgDataUrl(rk || mod?.code, label)
  }

  const resolveRowMediaList = (row) => {
    const rk = getRowKey(row)
    const ex = getRowMediaExtras(mod?.id, rk)
    const raw = [
      ex.mediaUrls,
      getPropCI(row, 'IntroUrl'),
      getPropCI(row, 'AttachFilePath'),
      getPropCI(row, 'MediaUrls'),
    ].filter(Boolean).join('\n')
    return splitMediaList(raw)
  }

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

      <div className="table-wrap" data-media-tick={mediaTick}>
        <table>
          <thead>
            <tr>
              {hasMediaCatalog && <th>Ảnh</th>}
              {cols.map(c => <th key={c}>{colLabel(c)}</th>)}
              {(mod.updatePath || mod.deletePath) && <th>Thao tác</th>}
            </tr>
          </thead>
          <tbody>
            {loading && <SkeletonRows cols={cols.length + (hasMediaCatalog ? 2 : 1)} rows={5} />}
            {!loading && displayRows.length === 0 && <tr><td colSpan={cols.length + (hasMediaCatalog ? 2 : 1)} className="center muted" style={{ padding: 20 }}>Chưa có dữ liệu.</td></tr>}
            {!loading && displayRows.map((row, idx) => (
              <tr key={getRowKey(row) + '_' + idx} className="clickable" onClick={() => setDetailRow(row)}>
                {hasMediaCatalog && (
                  <td>
                    <img
                      src={resolveRowPrimaryImage(row)}
                      alt={getRowKey(row) || mod.title}
                      style={{ width: 52, height: 34, objectFit: 'cover', borderRadius: 6, border: '1px solid var(--border)', display: 'block', background: '#fffbeb' }}
                      onError={e => {
                        const fb = buildCatalogSvgDataUrl(getRowKey(row) || mod.code, mod.title)
                        if (e.currentTarget.src !== fb) e.currentTarget.src = fb
                      }}
                    />
                  </td>
                )}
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
          {(() => {
            const rk = getRowKey(detailRow)
            const ex = getRowMediaExtras(mod.id, rk)
            const primaryImg = resolveRowPrimaryImage(detailRow)
            const mediaItems = resolveRowMediaList(detailRow)
            return (
              <div style={{ marginBottom: 14, padding: 10, borderRadius: 10, border: '1px solid var(--border)', background: 'var(--surface-subtle)' }}>
                <div style={{ display: 'flex', gap: 12, alignItems: 'center', marginBottom: 10 }}>
                  <img
                    src={primaryImg}
                    alt={rk || mod.title}
                    style={{ width: 88, height: 58, objectFit: 'cover', borderRadius: 8, border: '1px solid var(--border)', background: '#fffbeb', flexShrink: 0 }}
                    onError={e => {
                      const fb = buildCatalogSvgDataUrl(rk || mod.code, mod.title)
                      if (e.currentTarget.src !== fb) e.currentTarget.src = fb
                    }}
                  />
                  <div style={{ flex: 1, minWidth: 0 }}>
                    <div style={{ fontWeight: 700, fontSize: 13.5 }}>Hình ảnh, Video &amp; Tài liệu đính kèm</div>
                    <div className="muted" style={{ fontSize: 11.5 }}>Dán URL hoặc chọn tệp Ảnh / Video MP4 / PDF trực tiếp</div>
                  </div>
                </div>
                <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center', marginBottom: 8 }}>
                  <input
                    style={{ flex: 1, minWidth: 190 }}
                    value={ex.imageUrl || getPropCI(detailRow, 'ImageUrl') || ''}
                    onChange={e => {
                      saveRowMediaExtras(mod.id, rk, { ...ex, imageUrl: e.target.value })
                      setMediaTick(t => t + 1)
                    }}
                    placeholder="URL ảnh (https://, data:image/...)"
                  />
                  <label className="btn ghost xs" style={{ margin: 0, cursor: 'pointer' }}>
                    + Chọn ảnh
                    <input
                      type="file"
                      accept="image/*"
                      style={{ display: 'none' }}
                      onChange={ev => {
                        const file = ev.target.files?.[0]; ev.target.value = ''; if (!file) return
                        const rd = new FileReader()
                        rd.onload = () => {
                          saveRowMediaExtras(mod.id, rk, { ...ex, imageUrl: String(rd.result || '') })
                          setMediaTick(t => t + 1)
                        }
                        rd.readAsDataURL(file)
                      }}
                    />
                  </label>
                </div>
                <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
                  <input
                    style={{ flex: 1, minWidth: 190 }}
                    value={ex.mediaUrls || getPropCI(detailRow, 'IntroUrl') || getPropCI(detailRow, 'AttachFilePath') || ''}
                    onChange={e => {
                      saveRowMediaExtras(mod.id, rk, { ...ex, mediaUrls: e.target.value })
                      setMediaTick(t => t + 1)
                    }}
                    placeholder="URL Video MP4/WebM hoặc PDF (ngăn cách ; hoặc xuống dòng)"
                  />
                  <label className="btn ghost xs" style={{ margin: 0, cursor: 'pointer' }}>
                    + Chọn Video / PDF
                    <input
                      type="file"
                      accept="video/mp4,video/webm,.pdf,application/pdf,image/*"
                      style={{ display: 'none' }}
                      onChange={ev => {
                        const file = ev.target.files?.[0]; ev.target.value = ''; if (!file) return
                        const rd = new FileReader()
                        rd.onload = () => {
                          const v = String(rd.result || '')
                          saveRowMediaExtras(mod.id, rk, { ...ex, mediaUrls: ex.mediaUrls ? `${ex.mediaUrls}\n${v}` : v })
                          setMediaTick(t => t + 1)
                        }
                        rd.readAsDataURL(file)
                      }}
                    />
                  </label>
                </div>
                {mediaItems.length > 0 && (
                  <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginTop: 10 }}>
                    {mediaItems.map((src, i) =>
                      isVideoMediaSrc(src) ? (
                        <video key={i} src={src} controls preload="metadata" style={{ width: '100%', maxHeight: 210, borderRadius: 10, background: '#0f172a' }} />
                      ) : isPdfMediaSrc(src) ? (
                        <a key={i} href={src} target="_blank" rel="noreferrer" className="btn ghost xs">Tài liệu PDF #{i + 1} ↗</a>
                      ) : (
                        <img key={i} src={src} alt={`Tệp ${i + 1}`} style={{ width: 96, height: 64, objectFit: 'cover', borderRadius: 8, border: '1px solid var(--border)' }} />
                      )
                    )}
                  </div>
                )}
              </div>
            )
          })()}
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
    const ex = getRowMediaExtras(mod.id, editKey)
    mod.fields.forEach(f => {
      const existing = getPropCI(initialRow, f.name)
      const fallbackEx = f.name === 'ImageUrl' ? ex.imageUrl : (f.name === 'MediaUrls' || f.name === 'IntroUrl') ? ex.mediaUrls : ''
      obj[f.name] = existing !== undefined && existing !== null ? String(existing) : (fallbackEx || '')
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

      const rk = editKey || item[mod.keyParam] || ''
      if (rk && (form.ImageUrl !== undefined || form.MediaUrls !== undefined || form.IntroUrl !== undefined || form.LogoFilePath !== undefined || form.AttachFilePath !== undefined)) {
        saveRowMediaExtras(mod.id, rk, {
          imageUrl: form.ImageUrl || form.LogoFilePath || '',
          mediaUrls: form.MediaUrls || form.IntroUrl || form.AttachFilePath || '',
        })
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
            if (f.type === 'media-image' || f.type === 'media-file') {
              const isImg = f.type === 'media-image'
              const curVal = String(form[f.name] ?? '')
              return (
                <div key={f.name} style={{ gridColumn: '1 / -1' }}>
                  <label>{f.label}</label>
                  <div style={{ display: 'flex', gap: 8, alignItems: 'center', flexWrap: 'wrap' }}>
                    <input
                      type="text"
                      style={{ flex: 1, minWidth: 220 }}
                      placeholder={isImg ? 'Dán URL ảnh PNG/JPG/SVG hoặc chọn tệp...' : 'Dán URL Video MP4/WebM hoặc PDF hoặc chọn tệp...'}
                      value={curVal}
                      onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.value }))}
                    />
                    <label className="btn ghost sm" style={{ margin: 0, cursor: 'pointer' }}>
                      {isImg ? '+ Chọn ảnh' : '+ Chọn Video / PDF'}
                      <input
                        type="file"
                        accept={isImg ? 'image/*' : 'video/mp4,video/webm,.pdf,application/pdf,image/*'}
                        style={{ display: 'none' }}
                        onChange={ev => {
                          const file = ev.target.files?.[0]
                          ev.target.value = ''
                          if (!file) return
                          const rd = new FileReader()
                          rd.onload = () => {
                            const val = String(rd.result || '')
                            setForm(prev => ({
                              ...prev,
                              [f.name]: !isImg && prev[f.name] ? `${prev[f.name]}\n${val}` : val,
                            }))
                          }
                          rd.readAsDataURL(file)
                        }}
                      />
                    </label>
                  </div>
                  {curVal && (
                    <div style={{ marginTop: 8, display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
                      {splitMediaList(curVal).map((src, idx) =>
                        isVideoMediaSrc(src) ? (
                          <video key={idx} src={src} controls preload="metadata" style={{ maxWidth: 280, maxHeight: 160, borderRadius: 8, background: '#0f172a' }} />
                        ) : isPdfMediaSrc(src) ? (
                          <a key={idx} href={src} target="_blank" rel="noreferrer" className="btn ghost xs">Tài liệu PDF #{idx + 1} ↗</a>
                        ) : (
                          <img key={idx} src={src} alt={f.label} style={{ maxWidth: 160, maxHeight: 110, objectFit: 'cover', borderRadius: 8, border: '1px solid var(--border)' }} />
                        )
                      )}
                    </div>
                  )}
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
