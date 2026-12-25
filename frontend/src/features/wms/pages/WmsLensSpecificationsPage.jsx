import WmsSpecificationsManager from '../components/WmsSpecificationsManager'
import {
  createLensSpecifications,
  deleteLensSpecifications,
  listLensSpecifications,
  updateLensSpecifications,
} from '../services/lensSpecificationsService'

const fields = [
  {
    key: 'focalLengthMin',
    label: 'Minimum focal length (mm)',
    type: 'number',
    min: 1,
    max: 1000,
    step: 0.1,
  },
  {
    key: 'focalLengthMax',
    label: 'Maximum focal length (mm)',
    type: 'number',
    min: 1,
    max: 1000,
    step: 0.1,
  },
  {
    key: 'maximumAperture',
    label: 'Maximum aperture',
    type: 'number',
    min: 0.1,
    max: 99.99,
    step: 0.01,
  },
  { key: 'mountType', label: 'Mount type', maxLength: 50 },
  { key: 'lensType', label: 'Lens type', maxLength: 50 },
  {
    key: 'hasImageStabilization',
    label: 'Image stabilization',
    type: 'boolean',
  },
]

function validateLensSpecifications(request) {
  if (
    request.focalLengthMin !== null &&
    request.focalLengthMax !== null &&
    request.focalLengthMin > request.focalLengthMax
  ) {
    return 'Minimum focal length cannot exceed maximum focal length.'
  }

  return ''
}

export default function WmsLensSpecificationsPage() {
  return (
    <WmsSpecificationsManager
      categoryName="Lenses"
      createSpecifications={createLensSpecifications}
      deleteSpecifications={deleteLensSpecifications}
      fields={fields}
      listSpecifications={listLensSpecifications}
      subtitle="Manage focal range, aperture, mount, lens type, and stabilization for lens models."
      title="Lens specifications"
      updateSpecifications={updateLensSpecifications}
      validate={validateLensSpecifications}
    />
  )
}
