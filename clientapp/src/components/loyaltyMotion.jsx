import React from 'react'
import { SuitePendingStage, useSuiteChrome, useSuiteMotionPolicy } from './suiteMotion.jsx'
import './loyaltyMotion.css'

export function useLoyaltyChrome() {
  const ref = useSuiteChrome()
  const policy = useSuiteMotionPolicy()
  return { ref, micro: policy & 2 ? 'on' : 'off' }
}
export function useLoyaltyReadMotion() {
  return useSuiteMotionPolicy() & 2 ? 'on' : 'off'
}
export function LoyaltyPending({full = false, brand, ...props}) {
  return <SuitePendingStage {...props} full={full} brand={brand ?? (full ? 'MiniLoyalty' : undefined)} className="ml-pending" />
}
