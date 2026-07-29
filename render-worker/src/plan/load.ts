import planJson from '../../video-plan.sample.json';
import {VideoPlanSchema, type VideoPlan} from './schema';

export const loadVideoPlan = (): VideoPlan => VideoPlanSchema.parse(planJson);
