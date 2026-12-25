import WmsSpecificationsManager from '../components/WmsSpecificationsManager'
import {
  createCameraSpecifications,
  deleteCameraSpecifications,
  listCameraSpecifications,
  updateCameraSpecifications,
} from '../services/cameraSpecificationsService'

const fields = [
  { key: 'sensorType', label: 'Sensor type', maxLength: 50 },
  {
    key: 'resolutionMegapixels',
    label: 'Resolution (megapixels)',
    type: 'number',
    min: 0.01,
    max: 999.99,
    step: 0.01,
  },
  { key: 'videoCapability', label: 'Video capability', maxLength: 100 },
  { key: 'mountType', label: 'Mount type', maxLength: 50 },
  { key: 'autofocusSystem', label: 'Autofocus system', maxLength: 100 },
]

export default function WmsCameraSpecificationsPage() {
  return (
    <WmsSpecificationsManager
      categoryName="Cameras"
      createSpecifications={createCameraSpecifications}
      deleteSpecifications={deleteCameraSpecifications}
      fields={fields}
      listSpecifications={listCameraSpecifications}
      subtitle="Manage sensor, resolution, video, mount, and autofocus details for camera models."
      title="Camera specifications"
      updateSpecifications={updateCameraSpecifications}
    />
  )
}
