/** Id of the lane section a `LaneTabs` button controls. */
export const laneTabPanelId = (key: string) => `lane-panel-${key}`

/** Hides every lane but the chosen one below the phone breakpoint (tablets keep all lanes side by side). */
export const laneHiddenOnPhone = (key: string, active: string) => (key === active ? '' : 'max-sm:hidden')
