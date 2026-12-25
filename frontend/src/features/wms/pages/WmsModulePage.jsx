import { useParams } from 'react-router-dom'

const modules = {
  categories: 'Equipment Categories',
  models: 'Equipment Models',
  units: 'Equipment Units',
  cameras: 'Camera Specifications',
  lenses: 'Lens Specifications',
  maintenance: 'Maintenance Management',
  inspections: 'Inspection Management',
  storage: 'Storage Locations',
}

export default function WmsModulePage() {
  const { moduleKey } = useParams()
  const title = modules[moduleKey] || 'Warehouse Management'

  return (
    <section className="wms-page-heading">
      <div>
        <p className="wms-eyebrow">Warehouse workspace</p>
        <h1>{title}</h1>
        <p className="wms-page-description">
          This module is not available yet. No sample data is displayed.
        </p>
      </div>
    </section>
  )
}
